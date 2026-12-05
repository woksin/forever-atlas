local _, ns = ...
local version, maximumRows, maximumPending, maximumStats = 3, 512, 128, 32
local requestLifetime, maximumAttempts, refreshInterval = 30, 3, 86400
local pending, catalog, database, rowCount = {}, nil, nil, 0
local nextStatAttempt = setmetatable({}, { __mode = "k" })
local locations = { bags = "items", bank = "items", mail = "items", auctionMail = "records", equipment = "slots", auctions = "listings", lootLog = "items" }

local function itemApi()
    return ns.Api(C_Item, "GetItemInfo", GetItemInfo)
end

-- Current Classic links place suffixId after the enchant and four gem fields.
-- Legacy links have just itemId, enchantId, suffixId and uniqueId.
function ns.ItemLinkSuffixFree(link, id)
    link = ns.Value(link, "string")
    if not link or #link > 2048 or ns.LinkID(link, "item") ~= id then return end
    local payload = link:match("|Hitem:([%d:%-]+)|h") or link:match("^item:([%d:%-]+)$")
    if not payload then return end
    local fields = {}
    for field in (payload .. ":"):gmatch("([^:]*):") do fields[#fields + 1] = field end
    if not fields[1]:match("^%d+$") then return end
    if #fields == 1 then return true end
    local suffix = #fields == 4 and fields[3] or #fields >= 7 and fields[7]
    if suffix == "" then return true end
    if suffix and suffix:match("^%-?%d+$") then return tonumber(suffix) == 0 end
end

local function readStats(link)
    local raw = ns.Read(ns.Api(C_Item, "GetItemStats", GetItemStats), "table", link)
    if not raw then return end
    local stats, count = {}, 0
    for rawToken, rawValue in pairs(raw) do
        local token = ns.Value(rawToken, "string")
        local value = ns.Value(rawValue, "number")
        count = count + 1
        -- Reject a partial read: it would look like the omitted stats contribute zero.
        if count > maximumStats or not token or #token > 64 or not token:match("^[A-Za-z0-9_]+$")
            or not value or not (value >= -1000000 and value <= 1000000) then return end
        stats[token] = value
    end
    if count > 0 then
        local armor = stats.RESISTANCE0_NAME or stats.ITEM_MOD_ARMOR_SHORT or stats.ITEM_MOD_ARMOR or stats.ARMOR
        return stats, ns.Integer(armor, 0, 1000000)
    end
end

local function read(api, id, now, suffixFree)
    local ok, name, link, quality, level, required, _, _, stack, slot, icon, sell, class, subclass = ns.Call(api, id)
    name = ok and ns.Plain(name, 128)
    if not name then return end
    local file = ns.Integer(icon, 1)
    local stats, armor
    -- The observed instance must be suffix-free. Use the client's base link for that ID,
    -- not the equipped link (which can carry permanent enchant or gem fields).
    if suffixFree and ns.ItemLinkSuffixFree(link, id) then stats, armor = readStats(link) end
    return { observedAt = now, name = name, stats = stats, armor = armor, quality = ns.Integer(quality, 0), itemLevel = ns.Integer(level, 0),
        requiredLevel = ns.Integer(required, 0), classId = ns.Integer(class, 0), subclassId = ns.Integer(subclass, 0),
        equipSlot = ns.Plain(slot, 64), stackSize = ns.Integer(stack, 1), vendorSellCopper = ns.Integer(sell, 0, 9007199254740991),
        icon = file and tostring(file) or ns.Plain(icon, 256) }
end

local function selectDatabase()
    if database == ns.db then return end
    database, pending, catalog, rowCount = ns.db, {}, nil, 0
    local stored = ns.Value(database.items, "table")
    if stored and (stored.version == 2 or stored.version == version) and type(stored.byId) == "table" then
        catalog = stored
        for _ in pairs(catalog.byId) do rowCount = rowCount + 1 end
    end
end

function ns.RemoveItemObservations(cutoff)
    if not cutoff then
        local changed = ns.db.items ~= nil
        ns.db.items = nil
        database = nil
        selectDatabase() -- Drop pending reads and the cached row count along with the stored rows.
        return changed
    end
    selectDatabase()
    if not catalog then return false end
    local removed = 0
    for id, row in pairs(catalog.byId) do
        if type(row) == "table" and ns.ObservationIsOlder(row.observedAt, cutoff) then
            catalog.byId[id], removed = nil, removed + 1
        end
    end
    rowCount = rowCount - removed
    return removed > 0
end

local function writableCatalog()
    if not catalog then
        catalog = { version = version, byId = {} }
        database.items = catalog
    end
    catalog.version = version
    return catalog
end

-- Normal inserts already evict one old row. Repair inherited oversized catalogs on the next write.
local function trimCatalog(rows)
    if rowCount <= maximumRows then return end
    local ordered = {}
    for id, entry in pairs(rows) do
        if not ns.Integer(id, 1) or type(entry) ~= "table" then return end
        ordered[#ordered + 1] = { id = id, at = ns.Integer(entry.observedAt, 1, 253402300799) or 0 }
    end
    table.sort(ordered, function(a, b) return a.at < b.at or (a.at == b.at and a.id < b.id) end)
    for index = 1, rowCount - maximumRows do rows[ordered[index].id] = nil end
    rowCount = maximumRows
    ns.Touch()
end

local function store(id, row)
    local rows = writableCatalog().byId
    trimCatalog(rows)
    local previous = rows[id]
    if previous and (previous.observedAt > row.observedAt or
        (previous.observedAt == row.observedAt and (previous.stats or not row.stats))) then return end
    if not previous and rowCount >= maximumRows then
        local oldestId, oldestAt
        for key, entry in pairs(rows) do
            if not oldestAt or entry.observedAt < oldestAt or (entry.observedAt == oldestAt and key < oldestId) then
                oldestId, oldestAt = key, entry.observedAt
            end
        end
        if oldestAt >= row.observedAt then return end
        rows[oldestId], rowCount = nil, rowCount - 1
    end
    rows[id] = row
    nextStatAttempt[row] = previous and nextStatAttempt[previous] or nil
    if not previous then rowCount = rowCount + 1 end
    ns.Touch()
end

local function request(api, id, now, canQueue, suffixFree)
    if pending[id] then
        if suffixFree then pending[id].suffixFree = true end
        return false
    end
    local previous = catalog and catalog.byId[id]
    if previous then
        -- Aim to fill old v2 rows promptly, without querying stat-less gear on every bag change.
        local canFillStats = suffixFree and not previous.stats and now >= (nextStatAttempt[previous] or 0)
        if now - previous.observedAt < refreshInterval and not canFillStats then return false end
        if canFillStats then nextStatAttempt[previous] = now + 60 end
    end
    local row = read(api, id, now, suffixFree)
    if row then
        store(id, row)
    elseif canQueue then
        pending[id] = { expiresAt = now + requestLifetime, attempts = 1, suffixFree = suffixFree }
        return true
    end
    return false
end

function ns.ObserveItemInfo(sectionName, section, now)
    local rowField = locations[sectionName]
    if not rowField and sectionName ~= "recipes" then return end
    local api = itemApi()
    if not api or not ns.Enabled("items") then return end
    selectDatabase()
    local queued, seen, ids = 0, {}, {}
    for id, entry in pairs(pending) do
        if entry.expiresAt <= now then pending[id] = nil else queued = queued + 1 end
    end
    local skipped = 0
    local function observe(value, suffixFree)
        local id = ns.Integer(value, 1)
        if not id then return end
        if suffixFree == false then skipped = skipped + 1 end
        if seen[id] == nil then ids[#ids + 1] = id end
        seen[id] = seen[id] or suffixFree == true
    end
    if rowField then
        for _, row in ipairs(section[rowField] or {}) do observe(row.itemId, row.suffixFree) end
    else
        for _, book in ipairs(section.books or {}) do
            for _, recipe in ipairs(book.recipes) do observe(recipe.outputItemId) end
        end
    end
    for _, id in ipairs(ids) do
        if request(api, id, now, queued < maximumPending, seen[id]) then queued = queued + 1 end
    end
    if skipped > 0 then
        local stored = writableCatalog()
        stored.suffixStatsSkipped = math.min(2147483647, (ns.Integer(stored.suffixStatsSkipped, 0) or 0) + skipped)
        ns.Touch()
    end
end

ns.Capability("items", itemApi)
ns.ObserveEvent("items", "GET_ITEM_INFO_RECEIVED", function(value, success)
    selectDatabase()
    local id = ns.Integer(value, 1)
    local entry = id and pending[id]
    if not entry then return end
    local now, api = ns.Now(), itemApi()
    if not now or now >= entry.expiresAt or not api or not ns.Enabled("items") then
        pending[id] = nil
        return
    end
    if entry.attempts >= maximumAttempts or ns.Value(success, "boolean") == false then return end
    entry.attempts = entry.attempts + 1
    local row = read(api, id, now, entry.suffixFree)
    if row then
        pending[id] = nil
        store(id, row)
    end
end)
