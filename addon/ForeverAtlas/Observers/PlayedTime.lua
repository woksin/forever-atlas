local _, ns = ...
local maximumPending = 8
local sectionVersion = 1
local pending, sessionSeen = {}, false
local waitingForWorld, departureReading

-- Level and experience as the client reports them now. An absent value is unknown, not zero.
local function progress(entry, expectedLevel)
    local level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1, 1000)
    entry.level = expectedLevel or level
    -- Right after a level-up the client may still report the previous level's bar; do not pair it with the new level.
    if expectedLevel and level ~= expectedLevel then return entry end
    entry.xp = ns.Integer(ns.Read(UnitXP, "number", "player"), 0)
    entry.xpMax = ns.Integer(ns.Read(UnitXPMax, "number", "player"), 0)
    entry.restedXp = ns.Integer(ns.Read(GetXPExhaustion, "number"), 0)
    return entry
end

local function logoutReading()
    if not ns.Enabled("playedTime") or not ns.character then return end
    local at = ns.Now()
    if not at then return end
    return progress({ reason = "logout", at = at, isResting = ns.Read(IsResting, "boolean") })
end

local function stash(entry)
    if not ns.Enabled("playedTime") then return end
    entry.at = entry.at or ns.Now()
    if not entry.at then return end
    if #pending >= maximumPending then table.remove(pending, 1) end
    pending[#pending + 1] = entry
end

local function capture()
    if #pending == 0 or not ns.character then return end
    local old = ns.character.sections.playedTime
    if old and (type(old) ~= "table" or old.version ~= sectionVersion) then return end
    local stored = old and old.snapshots or {}
    if type(stored) ~= "table" then return end
    local queued = pending
    pending = {}

    local retained = {}
    for i = math.max(1, #stored + #queued - ns.PlayedTimeSnapshotLimit + 1), #stored do
        retained[#retained + 1] = stored[i]
    end
    -- The sequence lets the companion see where retained snapshots are not consecutive.
    local sequence = ns.Integer(old and old.sequence, 0, 2147483000) or 0
    for _, entry in ipairs(queued) do
        sequence = sequence + 1
        entry.recordId, entry.sequence = ns.RandomToken("progress", entry.at), sequence
        if entry.reason ~= "logout" then progress(entry, entry.expectedLevel) end
        entry.expectedLevel = nil
        retained[#retained + 1] = entry
    end
    ns.SetSection("playedTime", { version = sectionVersion, completeness = "partial", sequence = sequence, snapshots = retained })
end

ns.Capability("playedTime", function()
    return type(UnitLevel) == "function" and type(UnitXP) == "function" and type(UnitXPMax) == "function"
end)
ns.Capability("requestTimePlayed", function() return type(RequestTimePlayed) == "function" end)

-- The first world entry distinguishes an initial login from a UI reload when the client supplies the flags.
ns.ObserveEvent("playedTime", "PLAYER_LOGIN", function()
    waitingForWorld = ns.Enabled("playedTime") and ns.Now()
end)
ns.ObserveEvent("playedTime", "PLAYER_LEVEL_UP", function(level)
    stash({ reason = "levelUp", expectedLevel = ns.Integer(level, 1, 1000) })
end)
-- Fired by the client after /played or any addon's RequestTimePlayed. Only then is played time known.
ns.ObserveEvent("playedTime", "TIME_PLAYED_MSG", function(total, level)
    total = ns.Integer(total, 0, 4294967295)
    if not total then return end
    level = ns.Integer(level, 0, total)
    if level and ns.ObserveDingPlayedTime and ns.Enabled("playedTime") then ns.ObserveDingPlayedTime(level) end
    stash({ reason = "played", totalPlayedSeconds = total, levelPlayedSeconds = level })
    ns.QueueCategory("playedTime")
end)
ns.Observe("playedTime", capture, "PLAYER_LEVEL_UP")
-- Leaving the world also fires during transitions. Buffer one reading and only persist it on logout.
ns.ObserveEvent("playedTime", "PLAYER_LEAVING_WORLD", function() departureReading = logoutReading() end)
ns.ObserveEvent("playedTime", "PLAYER_LOGOUT", function()
    if waitingForWorld then stash({ reason = "login", at = waitingForWorld }) end
    local entry = departureReading or logoutReading()
    if entry then stash(entry) end
    capture()
end)

-- Opt-in and off by default. The request makes the client print its usual played-time lines; the chat frames are
-- not hooked or unregistered to hide them, because that would change frames this addon does not own.
ns.ObserveEvent("playedTime", "PLAYER_ENTERING_WORLD", function(isInitialLogin, isReload)
    departureReading = nil
    if waitingForWorld then
        waitingForWorld = false
        local initial = ns.Value(isInitialLogin, "boolean")
        if ns.Value(isReload, "boolean") == true then initial = false end
        stash({ reason = "login", initialLogin = initial })
        ns.QueueCategory("playedTime")
    end
    if sessionSeen then return end
    sessionSeen = true
    if ns.Value(isReload, "boolean") == true then return end
    if ns.Setting("requestPlayedOnLogin") == true and ns.Enabled("playedTime") then
        ns.Call(RequestTimePlayed)
    end
end)
