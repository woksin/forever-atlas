local _, ns = ...
local scanLimit, historyLimit = 40, 50
local previous, previousCharacter

local function aura(index)
    local read = ns.Api(C_UnitAuras, "GetBuffDataByIndex")
    if read then
        local ok, data = ns.Call(read, "player", index)
        if not ok or ns.IsSecret(data) then return "unreadable" end
        if data == nil then return "end" end
        data = ns.Value(data, "table")
        if not data then return "unreadable" end
        return "found", data.spellId, data.name, data.expirationTime
    end
    local ok, name, _, _, _, _, expires, _, _, _, spellId = ns.Call(UnitBuff, "player", index)
    if not ok or ns.IsSecret(name) then return "unreadable" end
    if name == nil then return "end" end
    return "found", spellId, name, expires
end

local function scan(clock)
    local buffs, world, complete = {}, {}, true
    for index = 1, scanLimit + 1 do
        local state, spellId, name, expires = aura(index)
        if state == "end" then break end
        if index > scanLimit or state == "unreadable" then
            complete = false
            break
        end
        spellId, name, expires = ns.Integer(spellId, 1), ns.Plain(name, 128), ns.Value(expires, "number")
        local remaining = expires and expires > 0 and ns.Integer(math.max(0, math.floor(expires - clock)), 0, 604800) or nil
        if spellId and name and (remaining or expires == 0) then
            buffs[#buffs + 1] = { spellId = spellId, name = name, remainingSeconds = remaining }
            if ns.IsWorldBuffSpell(spellId) then world[spellId] = name end
        else
            complete = false
        end
    end
    return buffs, world, complete
end

local function supportsLog()
    local classic = ns.Integer(WOW_PROJECT_CLASSIC, 1)
    if not classic or ns.Integer(WOW_PROJECT_ID, 1) ~= classic then return false end
    if ns.character.ruleset == "Hardcore" or ns.Read(ns.Api(C_GameRules, "IsHardcoreActive"), "boolean") == true then
        return false
    end
    local seasonal = ns.Read(ns.Api(C_Seasons, "HasActiveSeason"), "boolean")
    if seasonal ~= nil then return not seasonal end
    return ns.Read(ns.Api(C_Seasons, "GetActiveSeason"), "number") == 0
end

local function logWorldBuffs(characterKey, now, world, complete)
    local old = ns.Value(ns.character.sections.personalWorldBuffs, "table")
    local supported = ns.capabilities.activeBuffs and supportsLog()
    local rows = old and old.version == 1 and ns.Value(old.rows, "table") or {}
    if supported and complete and previous and previousCharacter == characterKey then
        local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 128) or ns.Plain(ns.Read(GetZoneText, "string"), 128)
        local gained = {}
        for spellId, name in pairs(world) do
            if not previous[spellId] then gained[#gained + 1] = { spellId = spellId, name = name } end
        end
        if #gained > 0 then
            table.sort(gained, function(a, b) return a.spellId < b.spellId end)
            for _, buff in ipairs(gained) do
                buff.id, buff.at, buff.zone = ns.RandomToken("world-buff", now), now, zone
            end
            for _, row in ipairs(rows) do
                if #gained >= historyLimit then break end
                gained[#gained + 1] = row
            end
            rows = gained
        end
    end
    -- A partial scan is not a baseline: jumping that gap could report a spurious gain.
    previous, previousCharacter = supported and complete and world or nil, characterKey
    if not old or old.version ~= 1 or old.supported ~= supported or old.rows ~= rows then
        local observedAt = math.max(now, old and ns.Integer(old.observedAt, 1, 253402300799) or now)
        ns.SetSection("personalWorldBuffs", { version = 1, completeness = "partial", supported = supported, rows = rows }, "activeBuffs", observedAt)
    end
end

local function capture()
    if ns.InCombat() then return end
    local inCombat = ns.Value(UnitAffectingCombat, "function")
    if inCombat then
        local ok, affects = ns.Call(inCombat, "player")
        if not ok or ns.IsSecret(affects) or (affects ~= nil and affects ~= false) then return end
    elseif not ns.Value(InCombatLockdown, "function") then
        return
    end
    local key, now = ns.LiveCharacterKey(), ns.Now()
    if not key or not now then return end
    local clock = ns.Read(GetTime, "number")
    if not ns.capabilities.activeBuffs or not clock or clock ~= clock or clock < 0 or clock == math.huge then
        logWorldBuffs(key, now, {}, false)
        return
    end
    local buffs, world, complete = scan(clock)
    ns.SetSection("activeBuffs", { version = 1, completeness = complete and "complete" or "partial", buffs = buffs }, nil, now)
    logWorldBuffs(key, now, world, complete)
end

ns.Capability("activeBuffs", function()
    return type(GetTime) == "function" and (ns.Api(C_UnitAuras, "GetBuffDataByIndex") or type(UnitBuff) == "function")
end)
function ns.ResetActiveBuffBaseline() previous = nil end
ns.ObserveEvent("activeBuffs", "PLAYER_ENTERING_WORLD", ns.ResetActiveBuffBaseline)
ns.Observe("activeBuffs", capture, "PLAYER_ENTERING_WORLD", "PLAYER_REGEN_ENABLED")
ns.ObserveEvent("activeBuffs", "UNIT_AURA", function(unit)
    if ns.Value(unit, "string") == "player" and ns.Enabled("activeBuffs") and not ns.InCombat() then
        ns.QueueCategory("activeBuffs")
    end
end)
ns.ObserveEvent("activeBuffs", "PLAYER_LOGOUT", function()
    if ns.Enabled("activeBuffs") then capture() end
end)
