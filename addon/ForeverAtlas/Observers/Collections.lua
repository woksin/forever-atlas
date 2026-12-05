local _, ns = ...
local limit = 512

local function capture(section, read)
    if not ns.capabilities[section] or ns.LiveCharacterKey() ~= ns.characterKey or not ns.characterKey then return end
    local ids, seen = {}, {}
    local function add(id)
        id = ns.Integer(id, 1)
        if id and not seen[id] then
            seen[id] = true
            ids[#ids + 1] = id
        end
    end
    read(add)
    if #ids > 0 then
        table.sort(ids)
        ns.SetSection(section, { completeness = "partial", ids = ids })
    end
end

local function companions(add)
    local count = ns.Integer(ns.Read(GetNumCompanions, "number", "CRITTER"), 0) or 0
    for index = 1, math.min(count, limit) do
        -- Use the learned summon spell ID, not the creature ID or the position in the companion list.
        local ok, _, _, spell = ns.Call(GetCompanionInfo, "CRITTER", index)
        if ok then add(spell) end
    end
end

local function isKnown(api, id)
    local ok, value = ns.Call(api, id)
    return ok and (ns.Value(value, "boolean") == true or ns.Value(value, "number") == 1)
end

local function titles(add)
    local count = ns.Integer(ns.Read(GetNumTitles, "number"), 0) or 0
    for index = 1, math.min(count, limit) do
        if isKnown(IsTitleKnown, index) then add(index) end
    end
end

local function toys(add)
    local count = ns.Integer(ns.Read(ns.Api(C_ToyBox, "GetNumToys"), "number"), 0) or 0
    local toyAt = ns.Api(C_ToyBox, "GetToyFromIndex")
    for index = 1, math.min(count, limit) do
        local id = ns.Integer(ns.Read(toyAt, "number", index), 1)
        if id and isKnown(PlayerHasToy, id) then add(id) end
    end
end

ns.Capability("companions", function()
    return ns.Value(GetNumCompanions, "function") and ns.Value(GetCompanionInfo, "function")
end)
ns.Capability("titles", function()
    return ns.Value(GetNumTitles, "function") and ns.Value(IsTitleKnown, "function")
end)
ns.Capability("toys", function()
    return ns.Api(C_ToyBox, "GetNumToys") and ns.Api(C_ToyBox, "GetToyFromIndex") and ns.Value(PlayerHasToy, "function")
end)
ns.Observe("companions", function() capture("companions", companions) end, "PLAYER_ENTERING_WORLD", "COMPANION_UPDATE", "PET_JOURNAL_LIST_UPDATE")
ns.Observe("titles", function() capture("titles", titles) end, "PLAYER_ENTERING_WORLD", "KNOWN_TITLES_UPDATE")
ns.Observe("toys", function() capture("toys", toys) end, "PLAYER_ENTERING_WORLD", "TOYS_UPDATED")
