local _, ns = ...
local section, capacity, interval = "rareSightings", 64, 2
local classifications = { rare = true, rareelite = true, elite = true, worldboss = true }
local last = {}

local function sight(unit)
    if not ns.Enabled(section) or not ns.character or not ns.Value(InCombatLockdown, "function") or ns.InCombat() then return end
    local now = ns.Now()
    if not now or (last[unit] and now - last[unit] < interval) then return end
    last[unit] = now
    if ns.LiveCharacterKey() ~= ns.characterKey or ns.Read(UnitIsPlayer, "boolean", unit) ~= false
        or ns.Read(UnitIsDeadOrGhost, "boolean", unit) ~= false then return end
    local classification = ns.Read(UnitClassification, "string", unit)
    if not classification or not classifications[classification] then return end
    local kind = ns.Plain(ns.Read(UnitGUID, "string", unit), 128)
    if not kind or not kind:match("^Creature%-") then return end
    local name = ns.Plain(ns.Read(UnitName, "string", unit), 96)
    local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 96) or ns.Plain(ns.Read(GetZoneText, "string"), 96)
    if not name or not zone then return end
    local old = ns.character.sections[section]
    if old and (type(old) ~= "table" or old.version ~= 1) then return end
    local rows = { { name = name, classification = classification, zone = zone, at = now } }
    for _, row in ipairs(old and ns.Value(old.rows, "table") or {}) do
        if #rows >= capacity then break end
        if type(row) == "table" and (row.name ~= name or row.zone ~= zone or row.classification ~= classification) then
            rows[#rows + 1] = row
        end
    end
    ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, now)
end

ns.ObserveEvent(section, "PLAYER_TARGET_CHANGED", function() sight("target") end)
ns.ObserveEvent(section, "UPDATE_MOUSEOVER_UNIT", function() sight("mouseover") end)
