local _, ns = ...
local section, spell, capacity, maxOutputs = "disenchantYields", 13262, 64, 16
local cast, window

local function clock()
    local now = ns.Read(GetTime, "number")
    return now and now >= 0 and now < math.huge and now or nil
end

local function available()
    return ns.character and ns.Enabled(section) and ns.Read(InCombatLockdown, "boolean") == false
        and ns.LiveCharacterKey() == ns.characterKey
end

local function bagItems()
    local slots = ns.Api(C_Container, "GetContainerNumSlots", GetContainerNumSlots)
    local links = ns.Api(C_Container, "GetContainerItemLink", GetContainerItemLink)
    local location = ns.Api(ItemLocation, "CreateFromBagAndSlot")
    local guidOf = ns.Api(C_Item, "GetItemGUID")
    if not slots or not links or not location or not guidOf then return end
    local items, total = {}, 0
    local lastBag = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS or NUM_BAG_SLOTS, 0, 8)
    if not lastBag then return end
    for bag = 0, lastBag do
        local count = ns.Integer(ns.Read(slots, "number", bag), 0, 80)
        if not count or total + count > 300 then return end
        total = total + count
        for slot = 1, count do
            local id = ns.LinkID(ns.Read(links, "string", bag, slot), "item")
            if id then
                local place = ns.Read(location, "table", ItemLocation, bag, slot)
                local guid = place and ns.Plain(ns.Read(guidOf, "string", place), 128)
                if guid and guid:match("^Item%-") then items[guid] = id end
            end
        end
    end
    return items
end

local function start(unit, token, spellId)
    if ns.Value(unit, "string") ~= "player" then return end
    cast, window = nil, nil
    if ns.Integer(spellId, 1) ~= spell or not available() then return end
    local key, now, items = ns.Plain(token, 128), clock(), bagItems()
    if key and now and items and next(items) then
        cast = { token = key, at = now, items = items, character = ns.characterKey, before = ns.character.sections[section] }
    end
end

local function succeeded(unit, token, spellId)
    if ns.Value(unit, "string") ~= "player" then return end
    local now = clock()
    if not cast or not now or now < cast.at or now - cast.at > 10 or not available()
        or ns.Plain(token, 128) ~= cast.token or ns.Integer(spellId, 1) ~= spell then cast = nil; return end
    cast.succeeded = now
end

local function stop(unit)
    if ns.Value(unit, "string") == "player" then cast = nil end
end

local function slotEvidence(slot)
    local id = ns.LinkID(ns.Read(GetLootSlotLink, "string", slot), "item")
    local ok, _, _, quantity = ns.Call(GetLootSlotInfo, slot)
    quantity = ok and ns.Integer(quantity, 1, 1000000)
    local sourceOk, guid, amount, extra = ns.Call(GetLootSourceInfo, slot)
    guid = ns.Plain(guid, 128)
    if id and quantity and sourceOk and guid and ns.Integer(amount, 1) == quantity and not ns.IsSecret(extra) and extra == nil then
        return id, quantity, guid
    end
end

local function capture(opened)
    if window and (window.closed or opened and window.opened) then window = nil end
    if window then window.opened = window.opened or opened; return end
    local pending, now = cast, clock()
    cast = nil
    if not pending or not pending.succeeded or not now or now < pending.succeeded or now - pending.succeeded > 3
        or not available() or ns.characterKey ~= pending.character then return end
    local count = ns.Integer(ns.Read(GetNumLootItems, "number"), 1, maxOutputs)
    if not count then cast = not opened and pending or nil; return end
    local input, offered = nil, {}
    for slot = 1, count do
        local id, quantity, guid = slotEvidence(slot)
        if not id or not pending.items[guid] or input and input ~= guid then return end
        input = guid
        offered[id] = math.min(1000000, (offered[id] or 0) + quantity)
    end
    local at = ns.Now()
    if not at then return end
    window = { input = input, itemId = pending.items[input], id = ns.RandomToken("disenchant", at), at = at,
        untilTime = now + 30, opened = opened, offered = offered, received = {},
        character = pending.character, before = pending.before }
end

function ns.DisenchantLootSource(slot, item, quantity)
    if not window or window.closed or ns.Read(InCombatLockdown, "boolean") ~= false then return end
    local id, count, guid = slotEvidence(slot)
    return id == item and count == quantity and guid == window.input
end

function ns.ObserveDisenchantReceipt(id, quantity)
    local now = clock()
    if not window or not now or now > window.untilTime or not available() or ns.characterKey ~= window.character then return end
    if not window.offered[id] then window = nil; return end
    local received = (window.received[id] or 0) + quantity
    if received > window.offered[id] then window = nil; return end
    window.received[id] = received
end

local function close()
    if not window or window.closed then return end
    local capture, now = window, clock()
    if not now or now > capture.untilTime then window = nil; return end
    capture.closed = true
    capture.untilTime = now + 3
    local scheduled = ns.Call(ns.Api(C_Timer, "After"), 3, function()
        if window ~= capture then return end
        window = nil
        if not available() or ns.characterKey ~= capture.character or ns.character.sections[section] ~= capture.before then return end
        local old, at = capture.before, ns.Now()
        if not at or at < capture.at or old and (type(old) ~= "table" or old.version ~= 1) then return end
        local materials = {}
        for id, quantity in pairs(capture.received) do materials[#materials + 1] = { itemId = id, quantity = quantity } end
        if #materials == 0 then return end
        table.sort(materials, function(left, right) return left.itemId < right.itemId end)
        local rows = { { id = capture.id, itemId = capture.itemId, at = capture.at, materials = materials } }
        for _, prior in ipairs(old and ns.Value(old.rows, "table") or {}) do
            if #rows >= capacity then break end
            rows[#rows + 1] = prior
        end
        ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, at)
    end)
    if not scheduled then window = nil end
end

ns.ObserveEvent(section, "UNIT_SPELLCAST_START", start)
ns.ObserveEvent(section, "UNIT_SPELLCAST_SUCCEEDED", succeeded)
ns.ObserveEvent(section, "UNIT_SPELLCAST_FAILED", stop)
ns.ObserveEvent(section, "UNIT_SPELLCAST_INTERRUPTED", stop)
ns.ObserveEvent(section, "LOOT_READY", function() capture(false) end)
ns.ObserveEvent(section, "LOOT_OPENED", function() capture(true) end)
ns.ObserveEvent(section, "LOOT_CLOSED", close)
ns.ObserveEvent(section, "PLAYER_ENTERING_WORLD", function() cast, window = nil, nil end)
