local _, ns = ...
local lifetime = 30 * 24 * 60 * 60
local maxRows = 1000
local active = {}

local function enabled()
    return ns.db and ns.db.settings.playersMet == true
end

local function prune(now)
    if not enabled() or type(ForeverAtlasPlayersMet) ~= "table" then
        ForeverAtlasPlayersMet = nil
        return
    end
    if not now then
        ForeverAtlasPlayersMet = nil
        return
    end
    local recent = {}
    local first = math.max(1, #ForeverAtlasPlayersMet - maxRows + 1)
    for index = first, #ForeverAtlasPlayersMet do
        local row = ForeverAtlasPlayersMet[index]
        local joined = type(row) == "table" and ns.Integer(row.joinedAt, now - lifetime, now)
        if joined and ns.Plain(row.name, 48) and ns.Plain(row.realm, 96) then
            recent[#recent + 1] = row
        end
    end
    ForeverAtlasPlayersMet = #recent > 0 and recent or nil
end

local function memberName(unit)
    local ok, name, realm = ns.Call(UnitFullName, unit)
    name = ok and ns.Plain(name, 48)
    if not name then return end
    if ns.IsSecret(realm) then return end
    local safeRealm = ns.Value(realm, "string")
    if safeRealm == "" or realm == nil then
        safeRealm = ns.Read(GetNormalizedRealmName, "string") or ns.Read(GetRealmName, "string")
    end
    realm = ns.Plain(safeRealm, 96)
    if realm then return name, realm, string.lower(name .. "\031" .. realm) end
end

local function close(row, now)
    row.leftAt = math.max(row.joinedAt, now)
    ns.Touch()
end

local function inspect(now)
    if not enabled() or not now then return end
    local count = ns.Integer(ns.Read(GetNumGroupMembers, "number"), 0, 40)
    local raid = ns.Read(IsInRaid, "boolean")
    if not count or (count > 0 and raid == nil) then return end
    local _, _, ownKey = memberName("player")
    if not ownKey then return end
    local seen, complete = {}, true
    local place
    if count > 0 then
        local ok, instance, kind = ns.Call(GetInstanceInfo)
        kind = ok and ns.Value(kind, "string")
        place = kind and kind ~= "none" and ns.Plain(instance, 128) or ns.Plain(ns.Read(GetRealZoneText, "string"), 128)
    end
    for index = 1, raid and count or math.max(0, count - 1) do
        -- Only the player's current group unit tokens; never friends, guild, chat, target or nameplates.
        local unit = (raid and "raid" or "party") .. index
        local name, realm, key = memberName(unit)
        local isSelf = ns.Read(UnitIsUnit, "boolean", unit, "player")
        if not key or isSelf == nil then
            complete = false
        elseif not isSelf and key ~= ownKey and ns.Read(UnitIsPlayer, "boolean", unit) == true then
            seen[key] = true
            local previous = active[key]
            if previous and place and previous.place and previous.place ~= place and previous.joinedAt < now then
                close(previous, now)
                active[key] = nil
            elseif previous and place and not previous.place then
                previous.place = place
                ns.Touch()
            end
            if not active[key] then
                local ok, _, class = ns.Call(UnitClass, unit)
                local row = { name = name, realm = realm, class = ok and ns.Plain(class, 24) or nil,
                    level = ns.Integer(ns.Read(UnitLevel, "number", unit), 1, 300), place = place, joinedAt = now }
                local history = ForeverAtlasPlayersMet or {}
                ForeverAtlasPlayersMet = history
                while #history >= maxRows do table.remove(history, 1) end
                history[#history + 1], active[key] = row, row
                ns.Touch()
            end
        elseif not isSelf and key ~= ownKey then
            complete = false
        end
    end
    if complete then
        for key, row in pairs(active) do
            if not seen[key] then close(row, now); active[key] = nil end
        end
    end
end

local function observe()
    if enabled() then inspect(ns.Now()) end
end

function ns.SetPlayersMet(value)
    ns.db.settings.playersMet = value == true or nil
    active = {}
    if value then observe() else ForeverAtlasPlayersMet = nil end
    ns.Touch()
end

function ns.ClearPlayersMet()
    ForeverAtlasPlayersMet, active = nil, {}
end

ns.On("PLAYER_LOGIN", function()
    local now = ns.Now()
    prune(now)
    inspect(now)
end)
ns.On("PLAYER_ENTERING_WORLD", observe)
ns.On("GROUP_ROSTER_UPDATE", observe)
ns.On("ZONE_CHANGED_NEW_AREA", observe)
ns.On("UNIT_NAME_UPDATE", function(unit)
    unit = ns.Value(unit, "string")
    if unit and (unit == "player" or unit:match("^party%d+$") or unit:match("^raid%d+$")) then observe() end
end)
ns.On("PLAYER_LOGOUT", function()
    if not enabled() then return end
    local now = ns.Now()
    if now then
        for _, row in pairs(active) do close(row, now) end
    end
    active = {}
    prune(now)
end)
