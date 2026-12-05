local _, ns = ...

local function row(index)
    local modern = ns.Api(C_Reputation, "GetFactionDataByIndex")
    if modern then
        local data = ns.Read(modern, "table", index)
        if data then
            return data.factionID, data.reaction, data.currentReactionThreshold, data.nextReactionThreshold, data.currentStanding
        end
    else
        local ok, _, _, standing, minimum, maximum, value, _, _, _, _, _, _, _, id = ns.Call(GetFactionInfo, index)
        if ok then return id, standing, minimum, maximum, value end
    end
end

local function progress(minimum, maximum, value)
    minimum = ns.Integer(minimum, -2147483648)
    maximum = ns.Integer(maximum, -2147483648)
    value = ns.Integer(value, -2147483648)
    -- The API exposes bar coordinates, not progress measured from the start of this standing.
    if minimum and maximum and value and value >= minimum and value <= maximum then
        local span = ns.Integer(maximum - minimum, 1)
        if span then return value - minimum, span end
    end
end

local function capture()
    if not ns.capabilities.reputation then return end
    local count = ns.Integer(ns.Read(ns.Api(C_Reputation, "GetNumFactions", GetNumFactions), "number"), 0)
    if not count then return end
    local factions = {}
    for i = 1, math.min(count, 200) do
        local id, standing, minimum, maximum, value = row(i)
        id = ns.Integer(id, 1)
        if id then
            standing = ns.Integer(standing, 1, 8)
            local withinStanding, span
            if standing then withinStanding, span = progress(minimum, maximum, value) end
            factions[#factions + 1] = { factionId = id, standing = standing, value = withinStanding, max = span }
        end
    end
    ns.SetSection("reputation", { completeness = "partial", factions = factions })
end

ns.Capability("reputation", function()
    return ns.Api(C_Reputation, "GetNumFactions", GetNumFactions) and ns.Api(C_Reputation, "GetFactionDataByIndex", GetFactionInfo)
end)
ns.Observe("reputation", capture, "PLAYER_ENTERING_WORLD", "UPDATE_FACTION")
