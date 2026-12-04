-- Unverified in a live Forever client
local _, ns = ...

local schema = 1
local addonVersion = "0.1.0"

function ns.RandomToken(prefix, now)
    return string.format("fa-%s-%x%06x%06x", prefix, now, math.random(0, 0xffffff), math.random(0, 0xffffff))
end

local function gameBuild()
    if type(GetBuildInfo) == "function" then
        local version, build = GetBuildInfo()
        version = ns.Value(version, "string")
        build = ns.Value(build, "string")
        if version and build then
            return string.format("%s (%s)", version, build)
        end
    end
    return "Unknown"
end

function ns.Initialize()
    local now = ns.Now()
    if not now then
        return false
    end
    if ForeverAtlasDB == nil then
        ForeverAtlasDB = {
            schema = schema,
            accountToken = ns.RandomToken("account", now),
            deviceId = ns.RandomToken("dev", now),
            exportGeneration = 0,
            exportedAt = now,
            characters = {},
        }
    end
    local db = ns.Value(ForeverAtlasDB, "table")
    if not db or db.schema ~= schema or type(db.characters) ~= "table" then
        return false
    end
    db.addonVersion = addonVersion
    db.gameBuild = gameBuild()
    ns.db = db
    return true
end

function ns.SetSection(name, section)
    local character = ns.character
    local now = ns.Now()
    if character and now then
        section.observedAt = now
        character.sections[name] = section
    end
end
