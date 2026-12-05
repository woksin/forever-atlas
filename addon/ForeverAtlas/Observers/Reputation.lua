local _, ns = ...

local function apis()
    local count, row = ns.Api(C_Reputation, "GetNumFactions"), ns.Api(C_Reputation, "GetFactionDataByIndex")
    if not count and GetNumFactions then count = ns.Value(GetNumFactions, "function") end
    if row then return count, row, true end
    if GetFactionInfo then return count, ns.Value(GetFactionInfo, "function"), false end
end

local function readRow(api, modern, index)
    if modern then
        local data = ns.Read(api, "table", index)
        if data then
            return data.name, data.reaction, data.currentReactionThreshold, data.nextReactionThreshold,
                data.currentStanding, data.isHeader, data.factionID
        end
    else
        local ok, name, _, standing, minimum, maximum, value, _, _, header, _, _, _, _, id = ns.Call(api, index)
        if ok then return name, standing, minimum, maximum, value, header, id end
    end
end

local function standingRow(api, modern, index)
    local name, standing, minimum, maximum, value, header, id = readRow(api, modern, index)
    name, id = ns.Plain(name, 128), ns.Integer(id, 0)
    if not name and not id then return end
    return {
        name = name, factionId = id, standingId = ns.Integer(standing, 0), isHeader = ns.Value(header, "boolean"),
        barMin = ns.Integer(minimum, -2147483648), barMax = ns.Integer(maximum, -2147483648),
        barValue = ns.Integer(value, -2147483648),
    }
end

local function legacyFaction(row)
    local standing = ns.Integer(row.standingId, 1, 8)
    local minimum, maximum, value = row.barMin, row.barMax, row.barValue
    local withinStanding, span
    -- The v1 goal tracker uses progress inside the standing, not the raw bar coordinates.
    if standing and minimum and maximum and value and value >= minimum and value <= maximum then
        span = ns.Integer(maximum - minimum, 1)
        if span then withinStanding = value - minimum end
    end
    return { factionId = row.factionId, standing = standing, value = withinStanding, max = span }
end

local function capture()
    if not ns.capabilities.reputation then return end
    local countApi, rowApi, modern = apis()
    local count = ns.Integer(ns.Read(countApi, "number"), 0)
    if not count then return end
    local factions, standings = {}, {}
    for i = 1, math.min(count, 200) do
        local row = standingRow(rowApi, modern, i)
        if row then
            standings[#standings + 1] = row
            if row.factionId and row.factionId > 0 then
                factions[#factions + 1] = legacyFaction(row)
            end
        end
    end
    ns.SetSection("reputation", { completeness = "partial", factions = factions, standings = standings })
end

ns.Capability("reputation", function()
    local count, row = apis()
    return count and row
end)
ns.Observe("reputation", capture, "PLAYER_ENTERING_WORLD", "UPDATE_FACTION")
