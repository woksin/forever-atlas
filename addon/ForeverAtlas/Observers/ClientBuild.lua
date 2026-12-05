local _, ns = ...

local function cvarReader()
    return ns.Value(GetCVar, "function") or ns.Api(C_CVar, "GetCVar")
end

local function capture()
    local section = {}
    local ok, version, build, date, tocVersion = ns.Call(GetBuildInfo)
    if ok then
        section.version = ns.Plain(version, 32)
        section.build = ns.Plain(build, 32)
        section.date = ns.Plain(date, 32)
        section.tocVersion = ns.Integer(tocVersion, 1)
    end
    section.realm = ns.Plain(ns.Read(GetRealmName, "string"), 128)
    section.normalizedRealm = ns.Plain(ns.Read(GetNormalizedRealmName, "string"), 128)
    section.portal = ns.Plain(ns.Read(cvarReader(), "string", "portal"), 32)
    section.projectId = ns.Integer(WOW_PROJECT_ID, 1)
    section.hardcoreActive = ns.Read(ns.Api(C_GameRules, "IsHardcoreActive"), "boolean")
    section.seasonActive = ns.Read(ns.Api(C_Seasons, "HasActiveSeason"), "boolean")
    section.activeSeasonId = ns.Integer(ns.Read(ns.Api(C_Seasons, "GetActiveSeason"), "number"), 0)
    if next(section) then
        section.completeness = "partial"
        ns.SetSection("clientBuild", section)
    end
end

ns.Capability("clientBuild", function()
    return ns.Value(GetBuildInfo, "function") or ns.Value(GetRealmName, "function")
        or ns.Value(GetNormalizedRealmName, "function") or cvarReader() or ns.Integer(WOW_PROJECT_ID, 1)
        or ns.Api(C_GameRules, "IsHardcoreActive") or ns.Api(C_Seasons, "HasActiveSeason") or ns.Api(C_Seasons, "GetActiveSeason")
end)
ns.Observe("clientBuild", capture, "PLAYER_ENTERING_WORLD")
