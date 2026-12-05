local _, ns = ...
local L = ns.L.holdingsSearch
local locations = { "bags", "bank", "mail", "auction" }
local maxResults = 8
local search

function ns.BuildHoldingsSearch(window, top)
    search = ns.Input(window, 345, L.input, 64)
    search:SetPoint("TOPLEFT", 20, top)
    search.input:SetScript("OnTextChanged", function(_, user)
        if user and ns.Showing("hub") then ns.RefreshUI(true) end
    end)
    search.input:SetScript("OnEnterPressed", function(self) self:ClearFocus(); ns.RefreshUI(true) end)
    search:Hide()
end

function ns.ShowHoldingsSearch(tab)
    local available = tab == "hub" and not ns.TooltipDeferral("alsoOn")
    search:SetShown(available)
    return available and 50 or 0
end

local function namesById()
    -- Schema 1 exports IDs only. The local Atlas catalog may have observed their names.
    local catalog = ns.Value(ns.db.items, "table")
    return catalog and ns.Value(catalog.byId, "table") or {}
end

local function rank(itemId, name, query, id)
    if itemId == id then return 0 end
    if not name then return end
    local start = name:find(query, 1, true)
    if start == 1 then return 1 end
    if start then return 2 end
end

local function find(cache, now, lifetime, query)
    local names, matches = namesById(), {}
    local id = query:match("^%d+$") and ns.Integer(tonumber(query), 1)
    for _, item in ipairs(cache.items) do
        local record = ns.Value(names[item.itemId], "table")
        local name = record and ns.Plain(record.name, 128)
        local key = name and name:lower()
        local priority = rank(item.itemId, key, query, id)
        if priority then
            local owners = {}
            for _, owner in ipairs(item.owners) do
                local age = now - owner.observedAt
                if age >= 0 and age <= lifetime then owners[#owners + 1] = { row = owner, age = age } end
            end
            if #owners > 0 then
                matches[#matches + 1] = { itemId = item.itemId, name = name, key = key or "", rank = priority, owners = owners }
            end
        end
    end
    table.sort(matches, function(a, b)
        if a.rank ~= b.rank then return a.rank < b.rank end
        if a.key ~= b.key then return a.key < b.key end
        return a.itemId < b.itemId
    end)
    return matches
end

local function showMatch(view, match, characters)
    view.Title(match.name and string.format(L.namedItem, match.name, match.itemId) or string.format(L.itemId, match.itemId))
    for _, owner in ipairs(match.owners) do
        local row, counts = owner.row, {}
        for _, key in ipairs(locations) do
            if row[key] then counts[#counts + 1] = string.format(ns.L.tooltipAlsoOn.locations[key], row[key]) end
        end
        view.Text(string.format(L.owner, characters[row.characterIndex], table.concat(counts, ", "), ns.RelativeAge(owner.age)))
    end
end

function ns.DrawHoldingsSearch(view)
    view.Title(L.title)
    local otherAddon = ns.TooltipDeferral("alsoOn")
    if otherAddon then view.Secondary(string.format(L.deferred, otherAddon)); return end

    local cache, now, lifetime = ns.CachedHoldings()
    if not cache then view.Secondary(L.unavailable); return end
    view.Secondary(string.format(L.age, ns.RelativeAge(now - cache.generatedAt)))
    view.Secondary(L.coverage)

    local query = ns.Read(search.input.GetText, "string", search.input)
    query = query and query:match("^%s*(.-)%s*$"):lower()
    if not query or query == "" then return end

    local matches = find(cache, now, lifetime, query)
    if #matches == 0 then view.Text(L.noMatch); return end
    for i = 1, math.min(maxResults, #matches) do showMatch(view, matches[i], cache.characters) end
    if #matches > maxResults then view.Secondary(string.format(L.more, maxResults, #matches)) end
end
