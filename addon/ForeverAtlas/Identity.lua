local _, ns = ...
local regions = { [1] = "US", [2] = "KR", [3] = "EU", [4] = "TW", [5] = "CN" }

local function key(now)
    -- The fallback lives in the game's per-character scope; never infer identity from realm or layer.
    local token = ns.Plain(ForeverAtlasCharacterToken, 128)
    local guid = ns.Plain(ns.Read(UnitGUID, "string", "player"), 128)
    if guid and ns.db.characters[guid] then return guid end
    if token and token:match("^fa%-char%-%x+$") and ns.db.characters[token] then return token end
    if guid then return guid end
    token = token and token:match("^fa%-char%-%x+$") and token or ns.RandomToken("char", now)
    ForeverAtlasCharacterToken = token
    return token
end

function ns.CaptureIdentity()
    local now = ns.Now()
    local name = ns.Plain(ns.Read(UnitName, "string", "player"), 128)
    if not now or not name then return end
    local _, _, class = ns.Call(UnitClass, "player")
    ns.SetCharacter(ns.characterKey or key(now), {
        name = name, class = ns.Plain(class, 48),
        race = ns.Plain(ns.Read(UnitRace, "string", "player"), 64),
        level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1),
        faction = ns.Plain(ns.Read(UnitFactionGroup, "string", "player"), 32),
        region = regions[ns.Integer(ns.Read(GetCurrentRegion, "number"), 1, 5) or 0] or "Unknown",
        ruleset = "Unknown", observedAt = now,
    })
end

ns.Capability("identity", function() return type(UnitName) == "function" end)
ns.Capability("playerGUID", function() return type(UnitGUID) == "function" end)
ns.Capability("region", function() return type(GetCurrentRegion) == "function" end)
ns.Observe("identity", ns.CaptureIdentity, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "PLAYER_LEVEL_UP")
