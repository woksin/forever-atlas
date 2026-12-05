local _, ns = ...
local maximumSlots, receiptSeconds, openSeconds = 64, 3, 30
local window, gather, spellNames
local bankOpen = false

-- Only gather families reported by the client. Never use the contents of a slot to guess its source.
local gatherSpells = {
    herb = { 2366, 2368, 3570, 11993, 28695, 50300, 74519 },
    ore = { 2575, 2576, 3564, 10248, 29354, 32606, 50310, 74517 },
    skinning = { 8613, 8617, 8618, 10768, 32678, 50305, 74522 },
}

local function clock()
    local value = ns.Read(GetTime, "number")
    if value and value >= 0 and value < math.huge then return value end
end

local function running()
    local session = ns.ActiveSession()
    if session and session.runningSince and session.lootCapture and ns.Enabled("sessions") then return session end
end

local function partial(session)
    if not session.lootCapture.partial then
        session.lootCapture.partial = true
        ns.Touch()
    end
end

local function gatherKind(spellId, name)
    if spellId then
        for kind, ids in pairs(gatherSpells) do
            for _, id in ipairs(ids) do if spellId == id then return kind, true end end
        end
    end
    if not spellNames then
        local api = ns.Api(C_Spell, "GetSpellName", GetSpellInfo)
        spellNames = {}
        for kind, ids in pairs(gatherSpells) do
            for _, id in ipairs(ids) do
                local familyName = ns.Plain(ns.Read(api, "string", id), 128)
                if familyName then spellNames[familyName] = kind end
            end
        end
    end
    return name and spellNames[name], next(spellNames) ~= nil
end

local function playerCast(unit, castOrName, rankOrId, _, legacyId)
    if ns.Value(unit, "string") ~= "player" or not running() then return end
    local now = clock()
    local kind = gatherKind(ns.Integer(rankOrId, 1) or ns.Integer(legacyId, 1), ns.Plain(castOrName, 128))
    gather = now and kind and { kind = kind, at = now } or nil
end

local function clearCast(unit)
    if ns.Value(unit, "string") == "player" then gather = nil end
end

local function slotKind(slot, quantity, fishing, cast, canDistinguish)
    if fishing then return "fishing" end
    local result = { ns.Call(GetLootSourceInfo, slot) }
    if not result[1] or #result < 3 or #result > maximumSlots * 2 + 1 or #result % 2 == 0 then return "unknown" end
    local kind, total
    for index = 2, #result, 2 do
        local guid = ns.Plain(result[index], 128)
        local prefix = guid and guid:match("^(%a+)-")
        local source = prefix == "Creature" and (cast == "skinning" and cast or "creature")
            or prefix == "GameObject" and ((cast == "herb" or cast == "ore") and cast or (canDistinguish and "chest" or "object"))
            or prefix == "Item" and "object" or "unknown"
        if kind and kind ~= source then return "unknown" end
        kind = source
        if quantity then
            local amount = ns.Integer(result[index + 1], 1, quantity)
            if not amount then return "unknown" end
            total = (total or 0) + amount
        end
    end
    return (not quantity or total == quantity) and kind or "unknown"
end

local function readSlots(snapshot, count)
    local fishing = ns.Read(IsFishingLoot, "boolean")
    local castOk, reportedCast = ns.Call(UnitCastingInfo, "player")
    local cast, readable = gatherKind(nil, ns.Plain(reportedCast, 128))
    cast = snapshot.cast or cast
    local canDistinguish = castOk and not ns.IsSecret(reportedCast) and readable and fishing ~= nil
    local rows, money = {}, nil
    for slot = 1, count do
        local itemId = ns.LinkID(ns.Read(GetLootSlotLink, "string", slot), "item")
        local slotType = ns.Integer(ns.Read(GetLootSlotType, "number", slot), 1)
        local ok, _, name, amount = ns.Call(GetLootSlotInfo, slot)
        if itemId and ok and ns.Integer(amount, 1, 1000000) then
            local kind = ns.DisenchantLootSource(slot, itemId, amount) and "disenchant" or slotKind(slot, amount, fishing, cast, canDistinguish)
            local row = rows[itemId]
            if row then
                row.offered = row.offered + amount
                if row.kind ~= kind then row.kind = "unknown" end
            else
                rows[itemId] = { offered = amount, kind = kind, chat = 0, gain = 0 }
            end
        elseif slotType == (ns.Integer(LOOT_SLOT_MONEY, 1) or 2) then
            local text = ok and ns.Plain(name, 256)
            if money or not text then snapshot.moneyAmbiguous = true end
            money = { text = text, kind = slotKind(slot, nil, fishing, cast, canDistinguish) }
        elseif slotType ~= (ns.Integer(LOOT_SLOT_CURRENCY, 1) or 3) then
            partial(snapshot.session)
        end
    end
    snapshot.rows, snapshot.money, snapshot.captured = rows, money, true
end

local function bagCounts(section, rows)
    if not section or section.completeness ~= "complete" then return end
    local counts = {}
    for _, item in ipairs(section.items) do
        if rows[item.itemId] then counts[item.itemId] = (counts[item.itemId] or 0) + item.quantity end
    end
    return counts
end

local function readBags()
    if ns.Enabled("bags") and not bankOpen and not ns.InCombat() then
        local ok, bags = ns.Call(ns.ReadBags, false)
        if ok then return bags end
    end
end

local function finish(snapshot)
    if window ~= snapshot then return end
    window = nil
    local session = running()
    if session ~= snapshot.session then return end
    for itemId, row in pairs(snapshot.rows) do
        -- These are two reports about the same offered quantity, not two independent receipts.
        local received = math.max(row.chat, row.gain)
        if received > 0 then ns.SessionAddReceipt(session, itemId, received, row.kind) end
        if received < row.offered or row.kind == "unknown" then partial(session) end
    end
    if snapshot.money and not snapshot.coinMatched then partial(session) end
end

local function current(now)
    if window and (window.session ~= running() or not now or now > window.deadline) then finish(window) end
    return window
end

local function capture(opened)
    local session, now = running(), clock()
    if not session then return end
    if not now then partial(session); return end
    local previous = current(now)
    local snapshot = previous
    if not previous or previous.closed or (opened and previous.opened) then
        if previous then finish(previous) end
        snapshot = { session = session, rows = {}, deadline = now + openSeconds,
            previousItems = previous and previous.rows, previousMoney = previous and previous.money ~= nil,
            previousDeadline = previous and math.min(previous.deadline, now + receiptSeconds),
            cast = gather and now - gather.at <= receiptSeconds and gather.kind or nil }
        window, gather = snapshot, nil
    end
    snapshot.opened = snapshot.opened or opened
    if snapshot.captured then return end
    local count = ns.Integer(ns.Read(GetNumLootItems, "number"), 0, maximumSlots)
    if not count or ns.InCombat() then partial(session); return end
    if count == 0 then return end
    readSlots(snapshot, count)
    if ns.LootHasCompetingWindow() then
        snapshot.moneyAmbiguous = true
    elseif next(snapshot.rows) then
        snapshot.before = bagCounts(readBags(), snapshot.rows)
    end
end

function ns.SessionLootBags(section)
    local snapshot = current(clock())
    if not snapshot or not snapshot.closed or not snapshot.before then return end
    local counts = bagCounts(section, snapshot.rows)
    if not counts then return end
    for itemId, row in pairs(snapshot.rows) do
        local gain = (counts[itemId] or 0) - (snapshot.before[itemId] or 0)
        if (snapshot.previousItems and snapshot.previousItems[itemId]) or gain > row.offered then
            row.gain, row.bagAmbiguous = 0, true
        elseif gain > 0 and not row.bagAmbiguous then
            row.gain = math.max(row.gain, gain)
        end
    end
end

local function discardBagEvidence()
    if not window then return end
    window.before = nil
    for _, row in pairs(window.rows) do row.gain = 0 end
end

function ns.SessionLootCompetingWindow()
    if window then window.moneyAmbiguous = true end
    discardBagEvidence()
end

local function close()
    local now = clock()
    local snapshot = current(now)
    if not snapshot or snapshot.closed then return end
    snapshot.closed, snapshot.deadline = true, now + receiptSeconds
    if snapshot.before then ns.SessionLootBags(readBags()) end
    ns.Call(ns.Api(C_Timer, "After"), receiptSeconds, function() finish(snapshot) end)
end

function ns.ResetSessionLoot()
    local snapshot = current(clock())
    if snapshot then finish(snapshot) end
    gather = nil
end

-- Build an anchored Lua pattern from the localized Blizzard format, including positional placeholders.
local function lootPattern(value)
    local format = ns.Value(value, "string")
    if not format or #format > 512 then return end
    local pattern, fields, cursor = { "^" }, {}, 1
    while cursor <= #format do
        local char = format:sub(cursor, cursor)
        if char ~= "%" then
            pattern[#pattern + 1] = char:gsub("([^%w%s])", "%%%1")
            cursor = cursor + 1
        else
            local tail = format:sub(cursor)
            local token, position, kind = tail:match("^(%%([12])%$([sd]))")
            if not token then token, kind = tail:match("^(%%([sd%%]))") end
            if not token then return end
            if kind == "%" then
                pattern[#pattern + 1] = "%%"
            elseif #fields < 2 and (not position or tonumber(position) == (kind == "s" and 1 or 2)) then
                fields[#fields + 1] = kind
                pattern[#pattern + 1] = kind == "s" and "(.+)" or "(%d+)"
            else
                return
            end
            cursor = cursor + #token
        end
    end
    pattern[#pattern + 1] = "$"
    return table.concat(pattern), fields
end

local function receipt(message, format, multiple)
    local pattern, fields = lootPattern(format)
    if not pattern or #fields ~= (multiple and 2 or 1) then return end
    local first, second = message:match(pattern)
    local link, amount = first, second
    if fields[1] == "d" then link, amount = second, first end
    if not link then return end
    local plainLink = link:match("^|c%x%x%x%x%x%x%x%x(.+)|r$") or link
    if not plainLink:match("^|Hitem:[^|]+|h[^|]*|h$") then return end
    local quantity = multiple and ns.Integer(tonumber(amount), 1, 1000000) or (not multiple and 1)
    return ns.LinkID(link, "item"), quantity
end

local function chatLoot(value)
    local now = clock()
    local snapshot = current(now)
    local message = ns.Value(value, "string")
    if not snapshot or not message or #message > 2048 then return end
    local itemId, amount = receipt(message, LOOT_ITEM_SELF_MULTIPLE, true)
    if not itemId then itemId, amount = receipt(message, LOOT_ITEM_SELF, false) end
    if not itemId or not amount then return end
    local row = snapshot.rows[itemId]
    if snapshot.previousItems and now <= snapshot.previousDeadline and snapshot.previousItems[itemId] then
        partial(snapshot.session)
    elseif not row then
        partial(snapshot.session)
        ns.SessionAddReceipt(snapshot.session, itemId, amount, "unknown")
    elseif row.chat + amount <= row.offered then
        row.chat = row.chat + amount
    else
        partial(snapshot.session)
    end
end

function ns.ConfirmSessionLootCoin(delta)
    local snapshot = current(clock())
    local money = snapshot and snapshot.money
    if not money or not money.text or snapshot.coinMatched or snapshot.previousMoney or snapshot.moneyAmbiguous then return end
    -- An open window alone is not proof. The observed positive purse change must match the reported money slot.
    local amount = ns.Integer(ns.Read(GetMoneyFromString, "number", money.text), 1, 9007199254740991)
    local formatted = ns.Read(GetCoinText, "string", delta)
    if amount == delta or (not amount and formatted == money.text) then
        snapshot.coinMatched = true
        if money.kind == "unknown" then partial(snapshot.session) end
        return money.kind
    end
end

ns.On("UNIT_SPELLCAST_START", playerCast)
ns.On("UNIT_SPELLCAST_SUCCEEDED", playerCast)
ns.On("UNIT_SPELLCAST_FAILED", clearCast)
ns.On("UNIT_SPELLCAST_INTERRUPTED", clearCast)
ns.On("LOOT_READY", function() capture(false) end)
ns.On("LOOT_OPENED", function() capture(true) end)
ns.On("LOOT_CLOSED", close)
ns.On("CHAT_MSG_LOOT", chatLoot)
ns.On("BANKFRAME_OPENED", function() bankOpen = true; discardBagEvidence() end)
ns.On("BANKFRAME_CLOSED", function() bankOpen = false end)
ns.On("PLAYER_ENTERING_WORLD", function() bankOpen = false; ns.ResetSessionLoot() end)
