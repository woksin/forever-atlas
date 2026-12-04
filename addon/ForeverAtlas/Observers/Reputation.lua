local _, ns = ...

local function row(index)
    local modern = ns.Api(C_Reputation, "GetFactionDataByIndex")
    if modern then
        local data = ns.Read(modern, "table", index)
        if data then return data.factionID, data.name, data.reaction, data.currentStanding end
    else
        local ok, name, _, standing, _, _, value, _, _, _, _, _, _, id = ns.Call(GetFactionInfo, index)
        if ok then return id, name, standing, value end
    end
end

local function capture()
    if not ns.capabilities.reputation then return end
    local count = ns.Integer(ns.Read(ns.Api(C_Reputation, "GetNumFactions", GetNumFactions), "number"), 0)
    if not count then return end
    local factions = {}
    for i = 1, math.min(count, 200) do
        local id, name, standing, value = row(i)
        id = ns.Integer(id, 1)
        if id then
            factions[#factions + 1] = { factionId = id, name = ns.Plain(name, 96),
                standing = ns.Integer(standing, 1, 8), value = ns.Integer(value, -2147483648) }
        end
    end
    ns.SetSection("reputation", { completeness = "partial", factions = factions })
end

ns.Capability("reputation", function()
    return ns.Api(C_Reputation, "GetNumFactions", GetNumFactions) and ns.Api(C_Reputation, "GetFactionDataByIndex", GetFactionInfo)
end)
ns.Observe("reputation", capture, "PLAYER_ENTERING_WORLD", "UPDATE_FACTION")
