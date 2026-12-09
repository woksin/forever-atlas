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

ns.Capability("stats", function() return type(UnitStat) == "function" or type(UnitHealthMax) == "function" end)
ns.Observe("stats", stats, "PLAYER_ENTERING_WORLD", "UNIT_STATS", "PLAYER_EQUIPMENT_CHANGED", "PLAYER_REGEN_ENABLED")
