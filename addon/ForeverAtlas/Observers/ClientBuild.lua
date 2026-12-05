local _, ns = ...

local function capture()
    local section = {}
    if GetBuildInfo then
        local ok, version, build, date, tocVersion = ns.Call(GetBuildInfo)
        if ok then
            section.version = ns.Plain(version, 32)
            section.build = ns.Plain(build, 32)
            section.date = ns.Plain(date, 32)
            section.tocVersion = ns.Integer(tocVersion, 1)
        end
    end
    if GetRealmName then
        section.realm = ns.Plain(ns.Read(GetRealmName, "string"), 128)
    end
    local isHardcoreActive = ns.Api(C_GameRules, "IsHardcoreActive")
    if isHardcoreActive then
        section.hardcoreActive = ns.Read(isHardcoreActive, "boolean")
    end
    if next(section) then
        section.completeness = "partial"
        ns.SetSection("clientBuild", section)
    end
end

ns.Capability("clientBuild", function()
    return type(GetBuildInfo) == "function" or type(GetRealmName) == "function" or ns.Api(C_GameRules, "IsHardcoreActive")
end)
ns.Observe("clientBuild", capture, "PLAYER_ENTERING_WORLD")
