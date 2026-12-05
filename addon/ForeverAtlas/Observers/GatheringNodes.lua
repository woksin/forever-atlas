local _, ns = ...
local section, capacity, slotLimit = "gatheringNodes", 96, 16
local cast, window, deferred

local function available()
    return ns.character and ns.Enabled(section) and ns.Read(InCombatLockdown, "boolean") == false
        and ns.LiveCharacterKey() == ns.characterKey
end

local function clock()
    local now = ns.Read(GetTime, "number")
    if now and now >= 0 and now < math.huge then return now end
end

local function succeeded(unit, tokenOrName, rankOrId, _, legacyId)
    if ns.Value(unit, "string") ~= "player" then return end
    cast = nil
    if not available() then return end
    local id = ns.Integer(rankOrId, 1) or ns.Integer(legacyId, 1)
    local kind = ns.GatherSpellKind(id, ns.Plain(tokenOrName, 128))
    local tick = clock()
    if kind and tick then cast = { kind = kind, tick = tick, character = ns.characterKey } end
end

local function spot()
    local mapId = ns.Integer(ns.Read(ns.Api(C_Map, "GetBestMapForUnit"), "number", "player"), 1)
    if not mapId then return end
    local point = ns.Read(ns.Api(C_Map, "GetPlayerMapPosition"), "table", mapId, "player")
    local ok, x, y = ns.Call(point and point.GetXY, point)
    x, y = ns.Value(x, "number"), ns.Value(y, "number")
    if ok and x and y and x >= 0 and x <= 1 and y >= 0 and y <= 1 and (x ~= 0 or y ~= 0) then
        return mapId, math.floor(x * 200 + 0.5), math.floor(y * 200 + 0.5)
    end
    return mapId
end

local function nodeName(source)
    for _, unit in ipairs({ "mouseover", "target" }) do
        if ns.Read(UnitGUID, "string", unit) == source then
            local name = ns.Plain(ns.Read(UnitName, "string", unit), 128)
            if name then return name end
        end
    end
end

local function loot(kind)
    local count = ns.Integer(ns.Read(GetNumLootItems, "number"), 1, slotLimit)
    if not count or ns.Read(IsFishingLoot, "boolean") == true then return end
    local expected = kind == "skinning" and "Creature-" or "GameObject-"
    local source, offered = nil, {}
    for slot = 1, count do
        local itemId = ns.LinkID(ns.Read(GetLootSlotLink, "string", slot), "item")
        local ok, _, _, quantity = ns.Call(GetLootSlotInfo, slot)
        quantity = ns.Integer(quantity, 1, 1000000)
        local read, guid, amount, extra = ns.Call(GetLootSourceInfo, slot)
        guid = ns.Plain(guid, 128)
        if not itemId or not ok or not quantity or not read or not guid or guid:sub(1, #expected) ~= expected or
            (source and source ~= guid) or ns.Integer(amount, 1) ~= quantity or ns.IsSecret(extra) or extra ~= nil then return end
        source = guid
        offered[itemId] = (offered[itemId] or 0) + quantity
        if offered[itemId] > 1000000 then return end
    end
    return source, offered
end

local function save(capture)
    if not available() or capture.character ~= ns.characterKey or ns.character.sections[section] ~= capture.before then return end
    local now, old = ns.Now(), capture.before
    if not now or now < capture.row.at or (old and (type(old) ~= "table" or old.version ~= 1)) then return end
    local items = {}
    for id, quantity in pairs(capture.received) do items[#items + 1] = { itemId = id, quantity = quantity } end
    if #items == 0 then return end
    table.sort(items, function(left, right) return left.itemId < right.itemId end)
    capture.row.items = items
    local rows = { capture.row }
    for _, row in ipairs(old and ns.Value(old.rows, "table") or {}) do
        if #rows >= capacity then break end
        rows[#rows + 1] = row
    end
    ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, now)
end

local function opened()
    local pending, previous = cast, window
    cast, window = nil, nil
    if not available() then return end
    if previous and previous.closed then save(previous) end
    if not pending or pending.character ~= ns.characterKey then return end
    local tick = clock()
    if not tick or tick < pending.tick or tick - pending.tick > 3 then return end
    local source, offered = loot(pending.kind)
    local at, zone = ns.Now(), ns.Plain(ns.Read(GetZoneText, "string"), 128)
    if not source or not at or not zone then return end
    local mapId, x, y = spot()
    window = { character = ns.characterKey, before = ns.character.sections[section], offered = offered, received = {},
        untilTime = tick + 30, row = { id = ns.RandomToken("gather", at), kind = pending.kind, nodeName = nodeName(source),
            zone = zone, mapId = mapId, x = x, y = y, at = at } }
end

function ns.ObserveGatherReceipt(id, quantity)
    if not window or not available() or window.character ~= ns.characterKey then return end
    local tick = clock()
    if not tick or tick > window.untilTime then window = nil; return end
    local received = (window.received[id] or 0) + quantity
    if not window.offered[id] or received > window.offered[id] then window = nil; return end
    window.received[id] = received
end

local function closed()
    if not window or window.closed then return end
    if not available() then window = nil; return end
    local snapshot, tick = window, clock()
    if not tick or tick > snapshot.untilTime then window = nil; return end
    snapshot.closed, snapshot.untilTime = true, tick + 3
    local scheduled = ns.Call(ns.Api(C_Timer, "After"), 3, function()
        if window ~= snapshot then return end
        window = nil
        ns.RunObserver(section, save, snapshot)
    end)
    if not scheduled then window = nil end
end

local function interrupt()
    if window and window.closed and next(window.received) then deferred = window end
    cast, window = nil, nil
end

local function resumed()
    local snapshot = deferred
    deferred = nil
    if snapshot then save(snapshot) end
end

local function invalidate() cast, window, deferred = nil, nil, nil end
ns.ObserveEvent(section, "UNIT_SPELLCAST_SUCCEEDED", succeeded)
ns.ObserveEvent(section, "LOOT_OPENED", opened)
ns.ObserveEvent(section, "LOOT_CLOSED", closed)
ns.ObserveEvent(section, "PLAYER_REGEN_DISABLED", interrupt)
ns.ObserveEvent(section, "PLAYER_REGEN_ENABLED", resumed)
ns.ObserveEvent(section, "PLAYER_ENTERING_WORLD", invalidate)
