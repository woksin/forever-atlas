local _, ns = ...
local category = "trainerVisits"
local visitLimit, serviceLimit = 8, 128
local openTrainer
local states = { available = true, unavailable = true, used = true, known = true }

local function readServices(count)
    local rows = {}
    for index = 1, math.min(count, serviceLimit) do
        local ok, name, rank, state = ns.Call(GetTrainerServiceInfo, index)
        name = ok and ns.Plain(name, 128)
        if name then
            state = ns.Value(state, "string")
            rows[#rows + 1] = {
                name = name, rank = ns.Plain(rank, 64),
                state = states[state] and (state == "used" and "known" or state) or nil,
                requiredLevel = ns.Integer(ns.Read(GetTrainerServiceLevelReq, "number", index), 1, 255),
                costCopper = ns.Integer(ns.Read(GetTrainerServiceCost, "number", index), 0, 2147483647),
            }
        end
    end
    return rows
end

local function capture()
    if not openTrainer or not ns.Enabled(category) or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local now = ns.Now()
    local trainer = ns.Plain(ns.Read(UnitName, "string", "npc"), 128)
    if not now or trainer ~= openTrainer then return end
    local count = ns.Integer(ns.Read(GetNumTrainerServices, "number"), 0)
    local previous = ns.character.sections[category]
    local visits = { { trainer = trainer, at = now, listedServices = count, services = readServices(count or 0) } }
    if type(previous) == "table" and previous.version == 1 then
        for _, visit in ipairs(ns.Value(previous.visits, "table") or {}) do
            if #visits >= visitLimit then break end
            if type(visit) == "table" and visit.trainer ~= trainer and ns.Integer(visit.at, 1, now) then visits[#visits + 1] = visit end
        end
    end
    ns.SetSection(category, { version = 1, completeness = "partial", visits = visits }, nil, now)
end

ns.Capability(category, function()
    return ns.Value(GetNumTrainerServices, "function") and ns.Value(GetTrainerServiceInfo, "function")
end)
-- Read while the client's trainer indices still refer to the opened trainer. Never change the filters.
ns.ObserveEvent(category, "TRAINER_SHOW", function()
    openTrainer = ns.Enabled(category) and ns.Plain(ns.Read(UnitName, "string", "npc"), 128) or nil
end)
ns.On("TRAINER_CLOSED", function() openTrainer = nil end)
ns.On("PLAYER_ENTERING_WORLD", function() openTrainer = nil end)
ns.Observe(category, capture, "TRAINER_SHOW", "TRAINER_UPDATE")
ns.GateScan(category, function() return openTrainer ~= nil end, "TRAINER_CLOSED", "PLAYER_ENTERING_WORLD")
