local _, ns = ...

local function stats()
    if not ns.capabilities.stats then return end
    local values = {}
    local attributes = { "strength", "agility", "stamina", "intellect", "spirit" }
    for index, name in ipairs(attributes) do
        local ok, _, effective = ns.Call(UnitStat, "player", index)
        if ok then values[name] = ns.Integer(effective, 0) end
    end
    values.maxHealth = ns.Integer(ns.Read(UnitHealthMax, "number", "player"), 1)
    if next(values) then ns.SetSection("stats", { completeness = "partial", values = values }) end
end

local function talents()
    if not ns.capabilities.talents then return end
    local loadoutId = ns.Integer(ns.Read(ns.Api(C_ClassTalents, "GetActiveConfigID"), "number"), 1)
    local tabs = ns.Integer(ns.Read(GetNumTalentTabs, "number"), 1)
    local ranks = {}
    for tab = 1, math.min(tabs or 0, 8) do
        local count = ns.Integer(ns.Read(GetNumTalents, "number", tab), 0) or 0
        for index = 1, math.min(count, 60) do
            local ok, _, _, _, _, rank = ns.Call(GetTalentInfo, tab, index)
            rank = ok and ns.Integer(rank, 1, 20)
            if rank then ranks[#ranks + 1] = { tab = tab, index = index, rank = rank } end
        end
    end
    if loadoutId or tabs then ns.SetSection("talents", { completeness = "partial", loadoutId = loadoutId, ranks = ranks }) end
end

ns.Capability("stats", function() return type(UnitStat) == "function" or type(UnitHealthMax) == "function" end)
ns.Capability("talents", function()
    return ns.Api(C_ClassTalents, "GetActiveConfigID") or (type(GetNumTalentTabs) == "function" and type(GetNumTalents) == "function"
        and type(GetTalentInfo) == "function")
end)
ns.Observe("stats", stats, "PLAYER_ENTERING_WORLD", "UNIT_STATS", "PLAYER_EQUIPMENT_CHANGED", "PLAYER_REGEN_ENABLED")
ns.Observe("talents", talents, "PLAYER_ENTERING_WORLD", "PLAYER_TALENT_UPDATE", "CHARACTER_POINTS_CHANGED", "TRAIT_CONFIG_UPDATED")
