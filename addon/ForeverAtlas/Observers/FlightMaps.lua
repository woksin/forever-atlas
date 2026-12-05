local _, ns = ...
local mapLimit, nodeLimit = 64, 128

local function readNodes()
    local count = ns.Integer(ns.Read(NumTaxiNodes, "number"), 1, 512)
    if not count or not ns.Value(TaxiNodeName, "function") then return end
    local nodes, seen, supported = {}, {}, false
    for index = 1, count do
        local state = ns.Read(TaxiNodeGetType, "string", index)
        if state == "CURRENT" or state == "REACHABLE" then
            supported = true
            local name = ns.Plain(ns.Read(TaxiNodeName, "string", index), 128)
            if name and not seen[name] then
                seen[name] = true
                nodes[#nodes + 1] = { name = name }
                if #nodes >= nodeLimit then break end
            end
        end
    end
    if supported then return nodes end
end

local function capture()
    if not ns.Enabled("flightMaps") or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 128) or ns.Plain(ns.Read(GetZoneText, "string"), 128)
    local now, nodes = ns.Now(), readNodes()
    if not zone or not now or not nodes then return end

    local previous = ns.Value(ns.character.sections.flightMaps, "table")
    local maps = { { zone = zone, observedAt = now, nodes = nodes } }
    if previous and previous.version == 1 then
        for _, map in ipairs(ns.Value(previous.maps, "table") or {}) do
            if #maps >= mapLimit then break end
            if type(map) == "table" and map.zone ~= zone then maps[#maps + 1] = map end
        end
    end
    ns.SetSection("flightMaps", { version = 1, completeness = "partial", maps = maps })
end

ns.Capability("flightMaps", function()
    return ns.Value(NumTaxiNodes, "function") and ns.Value(TaxiNodeName, "function") and ns.Value(TaxiNodeGetType, "function")
        and (ns.Value(GetRealZoneText, "function") or ns.Value(GetZoneText, "function"))
end)
-- Capture synchronously while the taxi slots refer to the map the player just opened.
ns.ObserveEvent("flightMaps", "TAXIMAP_OPENED", capture)
