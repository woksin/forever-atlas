local _, ns = ...

local function available()
    return ns.Value(GetGameTime, "function") and ns.Value(GetServerTime, "function") and ns.Value(GetRealmName, "function")
end

local function capture()
    if not ns.LiveCharacterKey() or not available() then return end
    local before = ns.Integer(ns.Read(GetServerTime, "number"), 1, 253402300799)
    local ok, hour, minute = ns.Call(GetGameTime)
    if not ok then return end
    hour, minute = ns.Integer(hour, 0, 23), ns.Integer(minute, 0, 59)
    local at = ns.Integer(ns.Read(GetServerTime, "number"), 1, 253402300799)
    local realm = ns.Plain(ns.Read(GetRealmName, "string"), 128)
    -- Don't combine a wall-clock minute with an epoch from across a minute boundary.
    if not (hour and minute and before and at and realm) or before > at or math.floor(before / 60) ~= math.floor(at / 60) then return end
    ns.SetSection("realmClock", { version = 1, completeness = "complete", realm = realm, minuteOfDay = hour * 60 + minute }, "realmClock", at)
end

ns.Capability("realmClock", available)
ns.Observe("realmClock", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD")
