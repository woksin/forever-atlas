local _, ns = ...
local version, capacity, maximumSlots, maximumWindowRows = 1, 2000, 64, 128
local pending, database

local function identify(value, target)
    local guid = ns.Plain(value, 128)
    local kind = guid and guid:match("^(%a+)-")
    local name = kind and guid == target and ns.Plain(ns.Read(UnitName, "string", "target"), 128) or nil
    if kind == "Creature" or kind == "GameObject" then
        local id = ns.Integer(tonumber(guid:match("^%a+%-%d+%-%d+%-%d+%-%d+%-(%d+)%-[%x]+$")), 1)
        if id then return kind, id, name end
    elseif kind == "Item" then
        -- The Item GUID identifies an instance, not an item entry ID.
        return kind, nil, name
    end
end

local function slotSources(slot, quantity, target)
    local result = { ns.Call(GetLootSourceInfo, slot) }
    if not result[1] or #result > maximumSlots * 2 + 1 then result = {} end
    local sources, attributed, complete = {}, 0, #result > 1
    for index = 2, #result, 2 do
        local kind, id, name = identify(result[index], target)
        local amount = quantity and ns.Integer(result[index + 1], 1, quantity)
        if kind and (not quantity or amount) then
            sources[#sources + 1] = { sourceType = kind, sourceId = id, sourceName = name, quantity = amount }
            attributed = attributed + (amount or 0)
        else
            complete = false
        end
    end
    if quantity then
        if attributed > quantity then sources, attributed = {}, 0 end
        if attributed < quantity then
            sources[#sources + 1], complete = { quantity = quantity - attributed }, false
        end
    end
    return sources, complete
end

local function nonItemSlot(slot)
    local kind = ns.Integer(ns.Read(GetLootSlotType, "number", slot), 1)
    return kind == (ns.Integer(LOOT_SLOT_MONEY, 1) or 2) or kind == (ns.Integer(LOOT_SLOT_CURRENCY, 1) or 3)
end

local function readSlot(slot, target)
    local id = ns.LinkID(ns.Read(GetLootSlotLink, "string", slot), "item")
    if id then
        local ok, _, _, quantity = ns.Call(GetLootSlotInfo, slot)
        quantity = ok and ns.Integer(quantity, 1)
        if not quantity then return end
        local sources, complete = slotSources(slot, quantity, target)
        return id, sources, complete
    end
    if nonItemSlot(slot) then
        local sources, complete = slotSources(slot, nil, target)
        return nil, sources, complete
    end
end

local function readWindow(count, now)
    local mapId = ns.Integer(ns.Read(ns.Api(C_Map, "GetBestMapForUnit"), "number", "player"), 1)
    local target = ns.Read(UnitGUID, "string", "target")
    local groups, bySource, rows, readable, identified = {}, {}, 1, 0, 0
    for slot = 1, count do
        local itemId, sources, complete = readSlot(slot, target)
        if sources and #sources > 0 then
            readable = readable + 1
            if complete then identified = identified + 1 end
            for _, source in ipairs(sources) do
                local key = (source.sourceType or "") .. ":" .. (source.sourceId or "")
                local group = bySource[key]
                if not group then
                    group = { sourceType = source.sourceType, sourceId = source.sourceId, items = {} }
                    bySource[key], groups[#groups + 1], rows = group, group, rows + 1
                end
                group.sourceName = group.sourceName or source.sourceName
                if itemId then
                    group.items[#group.items + 1] = { itemId = itemId, quantity = source.quantity }
                    rows = rows + 1
                end
                if rows > maximumWindowRows then return end
            end
        end
    end
    if #groups == 0 then return end
    return { observedAt = now, mapId = mapId, isRateSample = identified == count, sources = groups }, readable * (maximumSlots + 1) + identified
end

local function size(window)
    local rows = 1 + #window.sources
    for _, source in ipairs(window.sources) do rows = rows + #source.items end
    return rows
end

local function validLog(log)
    return type(log) == "table" and log.version == version and type(log.windows) == "table"
        and ns.Integer(log.nextIndex, 0, 9007199254740990) and ns.Integer(log.first, 0, log.nextIndex)
        and log.nextIndex - log.first <= capacity and ns.Integer(log.rows, 0, capacity)
end

function ns.RemoveLootObservations(cutoff)
    local log = ns.db.lootLog
    if not validLog(log) then return false end
    if not cutoff then
        local changed = next(log.windows) ~= nil
        pending = nil
        log.windows, log.first, log.rows = {}, log.nextIndex, 0
        return changed
    end

    local retained, rows = {}, 0
    for index = log.first, log.nextIndex - 1 do
        local window = log.windows[index % capacity + 1]
        if type(window) ~= "table" then return false end
        if not ns.ObservationIsOlder(window.observedAt, cutoff) then
            local ok, count = pcall(size, window)
            if not ok or count > maximumWindowRows then return false end
            retained[#retained + 1], rows = window, rows + count
        end
    end
    if #retained == log.nextIndex - log.first or rows > capacity then return false end
    -- Compact in capture order without moving the high-water mark or changing a recordId.
    local first, windows = log.nextIndex - #retained, {}
    for i, window in ipairs(retained) do windows[(first + i - 1) % capacity + 1] = window end
    log.windows, log.first, log.rows = windows, first, rows
    return true
end

local function store(window)
    local log = ns.db.lootLog
    if log == nil then
        log = { version = version, windows = {}, first = 0, nextIndex = 0, rows = 0 }
        ns.db.lootLog = log
    end
    if not validLog(log) then return end
    local rows = size(window)
    while log.rows + rows > capacity and log.first < log.nextIndex do
        local index = log.first % capacity + 1
        local oldest = log.windows[index]
        if type(oldest) ~= "table" then return end
        log.rows = log.rows - size(oldest)
        log.windows[index], log.first = nil, log.first + 1
    end
    window.recordId = string.format("%s-%.0f", ns.RandomToken("loot", window.observedAt), log.nextIndex)
    log.windows[log.nextIndex % capacity + 1] = window
    log.nextIndex, log.rows = log.nextIndex + 1, log.rows + rows
    ns.Touch()
end

local function capture()
    if database ~= ns.db then pending, database = nil, ns.db end
    if not ns.character or not ns.Enabled("lootLog") then return end
    local count = ns.Integer(ns.Read(GetNumLootItems, "number"), 1, maximumSlots)
    local now = ns.Now()
    if not count or not now then return end
    local window, score = readWindow(count, now)
    if not window then return end
    -- Both events may describe the same window; preserve early loot before auto-loot clears it.
    if not pending or count > pending.count or (count == pending.count and score > pending.score) then
        pending = { count = count, score = score, window = window }
    end
end

local function close()
    local snapshot = pending
    pending = nil
    if not snapshot or database ~= ns.db or not ns.Enabled("lootLog") then return end
    local window = snapshot.window
    store(window)
    if ns.ObserveItemInfo then
        local items = {}
        for _, source in ipairs(window.sources) do
            for _, item in ipairs(source.items) do items[#items + 1] = item end
        end
        ns.RunObserver("items", ns.ObserveItemInfo, "lootLog", { items = items }, window.observedAt)
    end
end

ns.Capability("lootLog", function() return ns.Api(nil, nil, GetNumLootItems) and ns.Api(nil, nil, GetLootSlotLink) end)
ns.ObserveEvent("lootLog", "LOOT_READY", capture)
ns.ObserveEvent("lootLog", "LOOT_OPENED", capture)
ns.ObserveEvent("lootLog", "LOOT_CLOSED", close)
ns.ObserveEvent("lootLog", "PLAYER_LOGOUT", close)
