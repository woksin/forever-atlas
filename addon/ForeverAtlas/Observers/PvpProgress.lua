local _, ns = ...
local category = "pvpProgress"

local function reportedProgress()
    -- Candidate Forever API. Consume only named values; the legacy scalar rank bar is not weekly progress.
    return ns.Read(ns.Api(C_PvP, "GetPVPRankProgress"), "table") or {}
end

local function currencyBalance(id)
    id = ns.Integer(id, 1)
    if not id then return end
    local info = ns.Read(ns.Api(C_CurrencyInfo, "GetCurrencyInfo"), "table", id)
    return info and ns.Integer(info.quantity, 0)
end

local function namedBalance(rows, name)
    local found
    for _, row in ipairs(rows) do
        if row.name == name then
            if found ~= nil then return end -- Duplicate names do not identify a currency.
            found = row.quantity
        end
    end
    return found
end

local function balances(progress)
    local honor = ns.Integer(progress.honor, 0) or currencyBalance(progress.honorCurrencyID)
        or ns.Integer(ns.Read(GetHonorCurrency, "number"), 0)
    local rankPoints = ns.Integer(progress.rankPoints, 0) or currencyBalance(progress.rankPointsCurrencyID)
    if honor ~= nil and rankPoints ~= nil then return honor, rankPoints end

    -- Use the same bounded client read as the named currencies observer, not a previous snapshot.
    local rows = ns.ReadNamedCurrencies() or {}
    return honor or namedBalance(rows, "Honor"), rankPoints or namedBalance(rows, "Rank Points")
end

local function classicRank()
    local id = ns.Integer(ns.Read(UnitPVPRank, "number", "player"), 0)
    if id == 0 then return 0 end
    if not id then return end
    local ok, _, rank = ns.Call(GetPVPRankInfo, id, "player")
    if ok then return ns.Integer(rank, 1, 14) end
end

local function bounds(exact, minimum, maximum)
    local value = ns.Integer(exact, 0)
    if value then return value, value end
    local low, high = ns.Integer(minimum, 0), ns.Integer(maximum, 0)
    if low and high and low <= high then return low, high end
end

local function capture()
    if not ns.LiveCharacterKey() then return end
    local old = ns.character.sections[category]
    if old ~= nil and (type(old) ~= "table" or old.version ~= 1) then return end
    local now = ns.Now()
    if not now then return end
    local progress = reportedProgress()
    local nextLow, nextHigh = bounds(progress.nextRankThreshold, progress.nextRankThresholdMin, progress.nextRankThresholdMax)
    local capLow, capHigh = bounds(progress.weeklyRankPointsCap, progress.weeklyRankPointsCapMin, progress.weeklyRankPointsCapMax)
    local honor, rankPoints = balances(progress)
    local section = {
        version = 1, completeness = "partial", verified = false,
        honor = honor, rankPoints = rankPoints,
        rank = ns.Integer(progress.rank, 0, 14) or classicRank(),
        weeklyHonor = ns.Integer(progress.weeklyHonor, 0),
        weeklyRankPoints = ns.Integer(progress.weeklyRankPoints, 0),
        nextRankThresholdMin = nextLow, nextRankThresholdMax = nextHigh,
        weeklyCapMin = capLow, weeklyCapMax = capHigh,
        weeklyResetsAt = ns.Integer(progress.weeklyResetsAt, now + 1, 253402300799),
    }
    if section.honor or section.rankPoints or section.rank or section.weeklyHonor or section.weeklyRankPoints or nextLow or capLow then
        ns.SetSection(category, section, nil, now)
    end
end

ns.Capability(category, function()
    return ns.Api(C_PvP, "GetPVPRankProgress") or ns.Value(GetHonorCurrency, "function")
        or (ns.Value(UnitPVPRank, "function") and ns.Value(GetPVPRankInfo, "function"))
        or ns.HasNamedCurrencies()
end)
ns.Observe(category, capture, "PLAYER_ENTERING_WORLD", "PLAYER_LOGOUT", "CURRENCY_DISPLAY_UPDATE",
    "HONOR_XP_UPDATE", "PLAYER_PVP_RANK_CHANGED", "UPDATE_BATTLEFIELD_STATUS")
