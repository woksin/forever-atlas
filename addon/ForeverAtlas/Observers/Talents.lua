local _, ns = ...
local maxTabs, maxTalentsPerTab, maxRank = 8, 60, 20

local function apis()
    return ns.Value(GetNumTalentTabs, "function"), ns.Value(GetTalentTabInfo, "function"),
        ns.Value(GetNumTalents, "function"), ns.Value(GetTalentInfo, "function")
end

local function texture(value)
    local fileId = ns.Integer(value, 1)
    return ns.Plain(value, 260) or (fileId and tostring(fileId))
end

local function tabDetails(api, index)
    local ok, first, second, third, fourth, fifth, sixth = ns.Call(api, index)
    if not ok then return end

    local name = ns.Plain(first, 128)
    if name then
        -- Name-first signatures put the icon and spent points in either order. Do not guess between two numbers.
        local secondIsString, thirdIsString = ns.Value(second, "string") ~= nil, ns.Value(third, "string") ~= nil
        local background = ns.Plain(fourth, 260)
        if secondIsString and not thirdIsString then return name, ns.Integer(third, 0), ns.Plain(second, 260), background end
        if thirdIsString and not secondIsString then return name, ns.Integer(second, 0), ns.Plain(third, 260), background end
        return name, nil, nil, background
    end

    -- The ID-first signature is (id, name, description, icon, pointsSpent, background, ...).
    name = ns.Plain(second, 128)
    if name and ns.Integer(first, 1) then
        return name, ns.Integer(fifth, 0), texture(fourth), texture(sixth)
    end
end

local function talentRow(api, tab, index)
    local ok, name, _, tier, column, rank, maximum = ns.Call(api, tab, index)
    if not ok then return end
    name, tier, column = ns.Plain(name, 128), ns.Integer(tier, 1), ns.Integer(column, 1)
    rank, maximum = ns.Integer(rank, 0, maxRank), ns.Integer(maximum, 1, maxRank)
    if name and tier and column and rank and maximum and rank <= maximum then
        return { index = index, name = name, tier = tier, column = column, rank = rank, maxRank = maximum }
    end
end

local function tabRow(tabApi, countApi, talentApi, index)
    local name, pointsSpent, icon, background = tabDetails(tabApi, index)
    local count = ns.Integer(ns.Read(countApi, "number", index), 0)
    local talents = {}
    for talent = 1, math.min(count or 0, maxTalentsPerTab) do
        local row = talentRow(talentApi, index, talent)
        if row then talents[#talents + 1] = row end
    end
    return { index = index, name = name, pointsSpent = pointsSpent, icon = icon, background = background, talents = talents }
end

local function capture()
    local tabsApi, tabApi, countApi, talentApi = apis()
    if not (tabsApi and tabApi and countApi and talentApi) then return end
    local count = ns.Integer(ns.Read(tabsApi, "number"), 0)
    if not count then return end

    local unspentPoints = ns.Integer(ns.Read(UnitCharacterPoints, "number", "player"), 0)
    local tabs, hasData = {}, unspentPoints ~= nil
    for index = 1, math.min(count, maxTabs) do
        local tab = tabRow(tabApi, countApi, talentApi, index)
        tabs[#tabs + 1] = tab
        hasData = hasData or tab.name ~= nil or #tab.talents > 0
    end
    if hasData then
        ns.SetSection("talents", { completeness = "partial", tabs = tabs, unspentPoints = unspentPoints })
    end
end

local function activeLoadoutName()
    local configId = ns.Integer(ns.Read(ns.Api(C_ClassTalents, "GetActiveConfigID"), "number"), 1)
    if not configId then return end
    local config = ns.Read(ns.Api(C_Traits, "GetConfigInfo"), "table", configId)
    return config and ns.Plain(config.name, 128)
end

local function activeSpecName()
    local index = ns.Integer(ns.Read(GetSpecialization, "number"), 1)
    if not index then return end
    local ok, _, name = ns.Call(GetSpecializationInfo, index)
    if ok then return ns.Plain(name, 128) end
end

local function pointSplit()
    local count = ns.Integer(ns.Read(GetNumTalentTabs, "number"), 1, maxTabs)
    if not count then return end
    local split, reported = {}, false
    for index = 1, count do
        local _, points = tabDetails(GetTalentTabInfo, index)
        split[index] = { points = points }
        reported = reported or points ~= nil
    end
    return reported and split or nil
end

local function captureSpec()
    local name = activeLoadoutName() or activeSpecName()
    local points = pointSplit()
    if name or points then
        ns.SetSection("specSnapshot", { completeness = "partial", unverified = true, name = name, pointsByTree = points or {} })
    end
end

ns.Capability("specSnapshot", function()
    return (ns.Api(C_ClassTalents, "GetActiveConfigID") and ns.Api(C_Traits, "GetConfigInfo"))
        or (ns.Value(GetSpecialization, "function") and ns.Value(GetSpecializationInfo, "function"))
        or (ns.Value(GetNumTalentTabs, "function") and ns.Value(GetTalentTabInfo, "function"))
end)
ns.Observe("specSnapshot", captureSpec, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "CHARACTER_POINTS_CHANGED",
    "PLAYER_TALENT_UPDATE", "ACTIVE_TALENT_GROUP_CHANGED", "PLAYER_SPECIALIZATION_CHANGED", "TRAIT_CONFIG_UPDATED")

ns.Capability("talents", function()
    local tabs, tab, count, talent = apis()
    return tabs and tab and count and talent
end)
-- Core registers each event with a guarded call; unsupported events never reach the queue.
ns.Observe("talents", capture, "PLAYER_LOGIN", "CHARACTER_POINTS_CHANGED", "PLAYER_TALENT_UPDATE")
