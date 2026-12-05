local _, ns = ...
local L = ns.L
local currentPage = 1
local pageSize = 15

local function changePage(nextPage)
    currentPage = nextPage
    ns.RefreshUI(true)
end

local function addWaypoints()
    local added, failed = ns.AddRouteToTomTom()
    if added then ns.Report(string.format(L.routeAdded, added, failed)) end
    ns.RefreshUI()
end

local function clearWaypoints()
    local removed, failed = ns.ClearAtlasWaypoints()
    if removed then ns.Report(string.format(L.routeCleared, removed, failed)) end
    ns.RefreshUI()
end

function ns.Panels.route(view)
    local route = ns.CachedRoute()
    if route then
        view.Title(string.format(L.routeCachedAt, ns.AgendaTime(route.generatedAt)))
        if ns.CanAddToTomTom() then view.Action(L.routeAdd, addWaypoints)
        else view.Secondary(L.routeTomTomUnavailable) end
    else
        view.Secondary(L.routeUnavailable)
    end
    if ns.CanClearAtlasWaypoints() then view.Action(L.routeClear, clearWaypoints) end
    if not route then return end

    if currentPage > 1 then view.Action(L.routePrevious, function() changePage(currentPage - 1) end) end
    local count = #route.waypoints
    for index = (currentPage - 1) * pageSize + 1, math.min(count, currentPage * pageSize) do
        local row = route.waypoints[index]
        view.Text(string.format(L.routeRow, index, row.label, row.mapId, row.x * 100, row.y * 100))
    end
    if count > currentPage * pageSize then view.Action(L.routeNext, function() changePage(currentPage + 1) end) end
    return true
end

ns.On("ADDON_LOADED", function(addon)
    if ns.Value(addon, "string") == "TomTom" and ns.Showing("route") then ns.RefreshUI() end
end)
