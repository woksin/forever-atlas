local _, ns = ...
local version, maximumRows, maximumPending = 2, 512, 128
local requestLifetime, maximumAttempts, refreshInterval = 30, 3, 86400
local pending, catalog, database, rowCount = {}, nil, nil, 0
local locations = { bags = "items", bank = "items", mail = "items", auctionMail = "records", equipment = "slots", auctions = "listings", lootLog = "items" }

local function itemApi()
    return ns.Api(C_Item, "GetItemInfo", GetItemInfo)
end

local function read(api, id, now)
    local ok, name, _, quality, level, required, _, _, stack, slot, icon, sell, class, subclass = ns.Call(api, id)
    name = ok and ns.Plain(name, 128)
    if not name then return end
    local file = ns.Integer(icon, 1)
    return { observedAt = now, name = name, quality = ns.Integer(quality, 0), itemLevel = ns.Integer(level, 0),
        requiredLevel = ns.Integer(required, 0), classId = ns.Integer(class, 0), subclassId = ns.Integer(subclass, 0),
        equipSlot = ns.Plain(slot, 64), stackSize = ns.Integer(stack, 1), vendorSellCopper = ns.Integer(sell, 0, 9007199254740991),
        icon = file and tostring(file) or ns.Plain(icon, 256) }
end

local function selectDatabase()
    if database == ns.db then return end
    database, pending, catalog, rowCount = ns.db, {}, nil, 0
    local stored = ns.Value(database.items, "table")
    if stored and stored.version == version and type(stored.byId) == "table" then
        catalog = stored
        for _ in pairs(catalog.byId) do rowCount = rowCount + 1 end
    end
end

local function store(id, row)
    if not catalog then
        catalog = { version = version, byId = {} }
        database.items = catalog
    end
    local rows = catalog.byId
    local previous = rows[id]
    if previous and previous.observedAt >= row.observedAt then return end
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
    if not previous then rowCount = rowCount + 1 end
    ns.Touch()
end

local function request(api, id, now, canQueue)
    if not id or pending[id] then return false end
    local previous = catalog and catalog.byId[id]
    if previous and now - previous.observedAt < refreshInterval then return false end
    local row = read(api, id, now)
    if row then
        store(id, row)
    elseif canQueue then
        pending[id] = { expiresAt = now + requestLifetime, attempts = 1 }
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
    local queued, seen = 0, {}
    for id, entry in pairs(pending) do
        if entry.expiresAt <= now then pending[id] = nil else queued = queued + 1 end
    end
    local function observe(value)
        local id = ns.Integer(value, 1)
        if not id or seen[id] then return end
        seen[id] = true
        if request(api, id, now, queued < maximumPending) then queued = queued + 1 end
    end
    if rowField then
        for _, row in ipairs(section[rowField] or {}) do observe(row.itemId) end
    else
        for _, book in ipairs(section.books or {}) do
            for _, recipe in ipairs(book.recipes) do observe(recipe.outputItemId) end
        end
    end
end

ns.Capability("items", itemApi)
ns.On("GET_ITEM_INFO_RECEIVED", function(value, success)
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
    local row = read(api, id, now)
    if row then
        pending[id] = nil
        store(id, row)
    end
end)
