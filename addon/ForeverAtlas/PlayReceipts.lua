local _, ns = ...
local category, maximumReceipts, maximumFactions = "playSessions", 20, 20
local openingWindow = 10
local maximumCopper = 9007199254740991
local state

local function active()
    if state and state.database == ns.db and ns.Enabled(category) then return state end
end

local function coin()
    if ns.Enabled("money") then return ns.Integer(ns.Read(GetMoney, "number"), 0, maximumCopper) end
end

local function xpBar()
    local level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1, 1000)
    local xp = ns.Enabled("xpGains") and ns.Integer(ns.Read(UnitXP, "number", "player"), 0)
    local max = xp and ns.Integer(ns.Read(UnitXPMax, "number", "player"), xp)
    return level, max and { level = level, xp = xp, max = max }
end

local function begin()
    if state or not ns.Enabled(category) then return end
    local at = ns.Now()
    if not at then return end
    local money, level, bar = coin(), xpBar()
    local deaths = ns.Enabled("deaths") and ns.capabilities.deaths and 0 or nil
    state = { database = ns.db, startedAt = at, opening = {}, deltas = {},
        startCoin = money, coin = money, startLevel = level, level = level,
        bar = level and bar or nil, xpDelta = level and bar and 0 or nil, deaths = deaths }
end

local function sampleXp()
    local session = active()
    if not session then return end
    local level, after = xpBar()
    local before = session.bar
    if session.expectedLevel and (not level or level < session.expectedLevel) then return end
    session.level = level
    if session.xpDelta ~= nil then
        if not (level and after and before) then
            session.xpDelta = nil
        elseif before.level == level and before.max == after.max then
            session.xpDelta = session.xpDelta + after.xp - before.xp
        elseif level == before.level + 1 and before.max > 0 and (before.max ~= after.max or after.xp < before.xp) then
            session.xpDelta = session.xpDelta + before.max - before.xp + after.xp
        else
            -- An ambiguous rollover cannot be bridged with guesses about the missing bar.
            session.xpDelta = nil
        end
    end
    session.bar, session.xpPending, session.expectedLevel = level and after or nil, nil, nil
end

local function bags(section)
    if section.completeness ~= "complete" then return end
    local count = 0
    for _, item in ipairs(section.items) do count = count + item.quantity end
    return ns.Integer(count, 0)
end

local function durability(section)
    if section.completeness ~= "complete" then return end
    local slots = {}
    for _, row in ipairs(section.slots) do
        if row.durabilityCurrent ~= nil then slots[row.slot] = row end
    end
    return next(slots) and slots or nil
end

local function durabilityDelta(before, after)
    local delta, compared = 0, false
    for slot, previous in pairs(before) do
        local current = after[slot]
        if current and current.itemId == previous.itemId and current.durabilityMaximum == previous.durabilityMaximum then
            delta, compared = delta + current.durabilityCurrent - previous.durabilityCurrent, true
        end
    end
    if compared then return ns.Integer(delta, -2147483647) end
end

local function reputation(section)
    local factions = {}
    for _, row in ipairs(section.standings) do
        if row.factionId and row.factionId > 0 then factions[row.factionId] = row end
    end
    return next(factions) and factions or nil
end

local function difference(before, after)
    if before ~= nil and after ~= nil then return after - before end
end

-- A live reading for the plan HUD, without a new scan or persisted receipt.
function ns.PlayReceiptReading()
    local session = active()
    if not session or (session.characterKey and session.characterKey ~= ns.characterKey) then return end
    return session.startedAt,
        ns.Enabled("money") and session.coin or nil,
        ns.Enabled("xpGains") and not session.xpPending and session.xpDelta or nil
end

local function reputationPoints(before, after)
    local low, high, value = before.barMin, before.barMax, before.barValue
    local nextLow, nextHigh, nextValue = after.barMin, after.barMax, after.barValue
    if not (low and high and value and nextLow and nextHigh and nextValue) then return end
    if high <= low or value < low or value > high or nextHigh <= nextLow or nextValue < nextLow or nextValue > nextHigh then return end
    if (low == nextLow and high == nextHigh and before.standingId == after.standingId) or high == nextLow or low == nextHigh then
        return nextValue - value
    end
end

local function reputationDelta(before, after)
    local changed, compared = {}, false
    for id, previous in pairs(before) do
        local current = after[id]
        if current then
            local points = reputationPoints(previous, current)
            local standing = difference(ns.Integer(previous.standingId, 1, 8), ns.Integer(current.standingId, 1, 8))
            if points or standing then
                compared = true
                if (points or 0) ~= 0 or (standing or 0) ~= 0 then
                    changed[#changed + 1] = { factionId = id, name = current.name, points = points, standing = standing }
                end
            end
        end
    end
    if not compared then return end
    table.sort(changed, function(a, b) return a.factionId < b.factionId end)
    for index = #changed, maximumFactions + 1, -1 do changed[index] = nil end
    return changed
end

local readings = { bags = bags, equipment = durability, reputation = reputation }
local differences = { bags = difference, equipment = durabilityDelta, reputation = reputationDelta }

-- Only fresh output from the existing observers; never scan here or use a prior session's SavedVariables.
function ns.ObservePlayReceiptSection(name, section, at)
    local read = readings[name]
    local session = read and active()
    if not session or at < session.startedAt then return end
    if session.characterKey and session.characterKey ~= ns.characterKey then return end
    session.characterKey = ns.characterKey
    local value = read(section)
    if session.opening[name] == nil and at - session.startedAt <= openingWindow then session.opening[name] = value end
    local before = session.opening[name]
    session.deltas[name] = before and value and differences[name](before, value) or nil
end

local function clearOn(name, ...)
    for _, event in ipairs({ ... }) do
        ns.On(event, function()
            local session = active()
            if session then session.deltas[name] = nil end
        end)
    end
end

local function played(total)
    local session = active()
    if not session or not ns.Enabled("playedTime") then return end
    local at = ns.Now()
    total = ns.Integer(total, 0, 4294967295)
    if not at or not total then return end
    local first, last = session.firstPlayed, session.lastPlayed
    if last and (at < last.at or total < last.total) then session.playedInvalid = true end
    if not first then session.firstPlayed = { at = at, total = total } end
    session.lastPlayed = { at = at, total = total }
end

local function close()
    local session = active()
    state = nil
    local at = ns.Now()
    if not session or not at or at < session.startedAt or not ns.character then return end
    if session.characterKey and session.characterKey ~= ns.characterKey then return end
    local old = ns.character.sections[category]
    if old and (type(old) ~= "table" or old.version ~= 1 or type(old.receipts) ~= "table") then return end
    local previousClose = old and ns.Integer(old.observedAt, 1, 253402300799)
    if previousClose and previousClose > at then return end

    local receipt = { receiptId = ns.RandomToken("play", session.startedAt), startedAt = session.startedAt, endedAt = at,
        coinCopper = ns.Enabled("money") and difference(session.startCoin, session.coin) or nil,
        levelDelta = difference(session.startLevel, session.level),
        xpDelta = ns.Enabled("xpGains") and not session.xpPending and ns.Integer(session.xpDelta, -4294967295, 4294967295) or nil,
        bagItemDelta = ns.Enabled("bags") and session.deltas.bags or nil,
        durabilityDelta = ns.Enabled("equipment") and session.deltas.equipment or nil,
        reputation = ns.Enabled("reputation") and session.deltas.reputation or nil,
        deaths = ns.Enabled("deaths") and session.deaths or nil }
    local first, last = session.firstPlayed, session.lastPlayed
    if ns.Enabled("playedTime") and first and last.at > first.at and first.at >= session.startedAt and last.at <= at and not session.playedInvalid then
        receipt.playedSeconds, receipt.playedFrom, receipt.playedTo = last.total - first.total, first.at, last.at
    end

    -- Newest first: the importer can truncate without losing newer receipts. No scans at logout/reload.
    local receipts = { receipt }
    local stored = old and old.receipts or {}
    for index = 1, math.min(#stored, maximumReceipts - 1) do receipts[#receipts + 1] = stored[index] end
    ns.SetSection(category, { version = 1, completeness = "partial", receipts = receipts }, nil, at)
end

-- Register before the source observers so a dirty signal is followed by, not after, a fresh cache update.
ns.ObserveEvent(category, "PLAYER_LOGIN", begin)
ns.ObserveEvent(category, "PLAYER_ENTERING_WORLD", begin)
ns.ObserveEvent(category, "PLAYER_MONEY", function()
    local session = active()
    if session then session.coin = coin() end
end)
ns.ObserveEvent(category, "PLAYER_LEVEL_UP", function(level)
    local session = active()
    if not session then return end
    session.expectedLevel = ns.Integer(level, 1, 1000)
    session.level, session.xpPending = session.expectedLevel, true
end)
ns.ObserveEvent(category, "PLAYER_XP_UPDATE", function(unit)
    if ns.Value(unit, "string") ~= "player" then return end
    local session = active()
    if not session then return end
    session.xpPending = true
    ns.QueueCategory(category)
end)
ns.ObserveAs(category, category, sampleXp, "PLAYER_LEVEL_UP")
ns.ObserveEvent(category, "PLAYER_DEAD", function()
    local session = active()
    if session and ns.Enabled("deaths") then session.deaths = (session.deaths or 0) + 1 end
end)
ns.ObserveEvent(category, "TIME_PLAYED_MSG", played)
clearOn("bags", "BAG_UPDATE", "BAG_UPDATE_DELAYED")
clearOn("equipment", "PLAYER_EQUIPMENT_CHANGED", "UPDATE_INVENTORY_DURABILITY", "MERCHANT_CLOSED")
clearOn("reputation", "UPDATE_FACTION")
ns.ObserveEvent(category, "PLAYER_LOGOUT", close)
