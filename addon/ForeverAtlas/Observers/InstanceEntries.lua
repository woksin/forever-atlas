local _, ns = ...
local previous
local maximumEntries = 200
local sectionVersion = 1

local function record(name, instanceId, difficulty, difficultyId, raid)
    if not ns.Enabled("instanceEntries") or not ns.character then return end
    local server = ns.Integer(ns.Read(GetServerTime, "number"), 1, 253402300799)
    local utc = ns.Integer(ns.Read(time, "number"), 1, 253402300799)
    if not server and not utc then return end

    local old = ns.character.sections.instanceEntries
    if old and (type(old) ~= "table" or old.version ~= sectionVersion) then return end
    local entries = old and old.entries or {}
    if type(entries) ~= "table" then return end
    local retained = {}
    for i = math.max(1, #entries - maximumEntries + 2), #entries do
        retained[#retained + 1] = entries[i]
    end
    retained[#retained + 1] = {
        recordId = ns.RandomToken("entry", server or utc), name = name, instanceId = instanceId,
        difficulty = difficulty, difficultyId = difficultyId, raid = raid, enteredAtServer = server, enteredAtUtc = utc,
    }
    ns.SetSection("instanceEntries", { version = sectionVersion, completeness = "partial", entries = retained })
    return retained[#retained]
end

local function capture()
    local ok, name, kind, difficultyId, difficulty, _, _, _, instanceId = ns.Call(GetInstanceInfo)
    if not ok then return end
    kind = ns.Value(kind, "string")
    if kind == "none" or kind == "arena" or kind == "pvp" then
        if previous then ns.EndInstanceRecap() end
        previous = false
        return
    end
    if kind ~= "party" and kind ~= "raid" then return end

    name, instanceId = ns.Plain(name, 96), ns.Integer(instanceId, 1)
    difficultyId, difficulty = ns.Integer(difficultyId, 1), ns.Plain(difficulty, 64)
    local current = { kind = kind, id = instanceId, name = name, difficultyId = difficultyId }
    local entered = previous == false or (previous and (previous.kind ~= kind
        or (previous.id and instanceId and previous.id ~= instanceId)
        or (not previous.id and not instanceId and previous.name and name and previous.name ~= name)
        or (previous.difficultyId and difficultyId and previous.difficultyId ~= difficultyId)))
    -- First sample is a baseline, not proof of a new entry (login or reload inside an instance).
    previous = current
    if entered then
        ns.AbandonInstanceRecap()
        local entry = record(name, instanceId, difficulty, difficultyId, kind == "raid")
        if entry then ns.BeginInstanceRecap(entry.recordId, name, entry.enteredAtServer or entry.enteredAtUtc) end
    end
end

ns.Capability("instanceEntries", function()
    return type(GetInstanceInfo) == "function" and (type(GetServerTime) == "function" or type(time) == "function")
end)
-- Keep the baseline even while collection is disabled. This does not add an OnUpdate or poll the client.
ns.ObserveAs("instanceEntries", "identity", capture, "PLAYER_ENTERING_WORLD", "ZONE_CHANGED_NEW_AREA")
