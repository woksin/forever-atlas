-- Unverified in a live Forever client
local _, ns = ...
local characterKey

local function playerKey(now)
    local guid = ns.Read(UnitGUID, "string", "player")
    if guid and guid ~= "" then
        return guid
    end
    -- Use WoW's per-character scope to find the key without inferring a realm.
    local token = ns.Value(ForeverAtlasCharacterToken, "string")
    if not token or not token:match("^fa%-char%-%x+$") then
        token = ns.RandomToken("char", now)
        ForeverAtlasCharacterToken = token
    end
    return token
end

local function playerClass()
    if type(UnitClass) == "function" then
        local _, fileClass = UnitClass("player")
        return ns.Value(fileClass, "string")
    end
end

local function capture()
    local name = ns.Read(UnitName, "string", "player")
    local now = ns.Now()
    if not now or not name or name == "" then
        return
    end
    characterKey = characterKey or playerKey(now)
    local character = ns.db.characters[characterKey] or {
        sections = { bank = { completeness = "unknown" } },
    }
    character.name = name
    character.class = playerClass()
    character.race = ns.Read(UnitRace, "string", "player")
    character.level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1)
    character.faction = ns.Read(UnitFactionGroup, "string", "player")
    character.region = "Unknown"
    character.ruleset = "Unknown"
    character.observedAt = now
    ns.db.characters[characterKey] = character
    ns.character = character
end

ns.Observe(capture, "PLAYER_LOGIN", "PLAYER_LEVEL_UP")
