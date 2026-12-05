local _, ns = ...
local watched, pending
local owner, owned = {}, {}

local function loadedTomTom()
    local isLoaded = ns.Api(C_AddOns, "IsAddOnLoaded", IsAddOnLoaded)
    if ns.Read(isLoaded, "boolean", "TomTom") == true then return ns.Value(TomTom, "table") end
end

function ns.CanAddToTomTom()
    local tomtom = loadedTomTom()
    return tomtom and ns.Value(tomtom.AddWaypoint, "function") ~= nil
end

local function watchRemovals(tomtom)
    if watched == tomtom then return true end
    if not ns.Value(tomtom.RemoveWaypoint, "function") then return false end
    local ok, result = ns.Call(tomtom.RegisterCallback, owner, "WaypointRemoved", function(_, value)
        local uid = ns.Value(value, "table")
        if watched ~= tomtom or not uid then return end
        owned[uid] = nil
        if pending and uid.foreverAtlasRouteToken == pending then pending.removed = true end
    end)
    if not ok or ns.IsSecret(result) or result == false then return false end
    watched, owned = tomtom, {}
    return true
end

function ns.AddRouteToTomTom()
    local tomtom = loadedTomTom()
    local route = ns.CachedRoute()
    if ns.InCombat() or not tomtom or not route or not ns.Value(tomtom.AddWaypoint, "function") then return end
    local canTrack = watchRemovals(tomtom)
    local added, failed = 0, 0
    for _, waypoint in ipairs(route.waypoints) do
        -- TomTom returns the pre-existing uid on duplicates without copying these options.
        local token = {}
        pending = token
        local ok, value = ns.Call(tomtom.AddWaypoint, tomtom, waypoint.mapId, waypoint.x, waypoint.y, {
            title = waypoint.label, from = "Forever Atlas", persistent = false, crazy = false,
            silent = true, foreverAtlasRouteToken = token,
        })
        pending = nil
        local uid = ok and ns.Value(value, "table")
        if not uid then
            failed = failed + 1
        elseif uid.foreverAtlasRouteToken == token and not token.removed then
            if canTrack then owned[uid] = true end
            added = added + 1
        end
    end
    return added, failed
end

function ns.CanClearAtlasWaypoints()
    local tomtom = loadedTomTom()
    return tomtom and tomtom == watched and next(owned) ~= nil and ns.Value(tomtom.RemoveWaypoint, "function") ~= nil
end

function ns.ClearAtlasWaypoints()
    local tomtom = loadedTomTom()
    if ns.InCombat() or not tomtom or tomtom ~= watched or not ns.Value(tomtom.RemoveWaypoint, "function") then return end
    local removed, failed = 0, 0
    for uid in pairs(owned) do
        if ns.Call(tomtom.RemoveWaypoint, tomtom, uid) then
            owned[uid] = nil
            removed = removed + 1
        else
            failed = failed + 1
        end
    end
    return removed, failed
end
