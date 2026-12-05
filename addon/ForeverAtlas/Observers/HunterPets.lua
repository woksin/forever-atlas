local _, ns = ...
local section, maximum = "hunterPets", 64
local stableOpen = false

local function hunterReady()
    if not ns.Enabled(section) or not ns.character or ns.Read(InCombatLockdown, "boolean") ~= false then return end
    local ok, _, class = ns.Call(UnitClass, "player")
    return ok and ns.Value(class, "string") == "HUNTER" and ns.LiveCharacterKey() == ns.characterKey
end

local function store(field, reading, now)
    local old = ns.character.sections[section]
    if old and (type(old) ~= "table" or old.version ~= 1) then return end
    local result = { version = 1, completeness = "partial", active = old and old.active, stable = old and old.stable }
    result[field] = reading
    ns.SetSection(section, result, nil, now)
end

local function pet(name, family, level)
    name, family, level = ns.Plain(name, 96), ns.Plain(family, 96), ns.Integer(level, 1, 1000)
    if name and (family or level) then return { name = name, family = family, level = level } end
end

local function active()
    if not hunterReady() or ns.Read(UnitExists, "boolean", "pet") ~= true then return end
    local now = ns.Now()
    local reading = pet(ns.Read(UnitName, "string", "pet"), ns.Read(UnitCreatureFamily, "string", "pet"), ns.Read(UnitLevel, "number", "pet"))
    if not now or not reading then return end
    reading.loyalty = ns.Plain(ns.Read(GetPetLoyalty, "string"), 96)
    reading.happiness = ns.Integer(ns.Read(GetPetHappiness, "number"), 1, 3)
    store("active", { at = now, pet = reading }, now)
end

local function legacy()
    local slots = ns.Integer(ns.Read(GetNumStableSlots, "number"), 0, maximum)
    if not slots or not ns.Value(GetStablePetInfo, "function") then return end
    local rows = {}
    for slot = 1, slots do
        local ok, _, name, level, family = ns.Call(GetStablePetInfo, slot)
        if not ok or ns.IsSecret(name) then return end
        if name ~= nil then
            local row = pet(name, family, level)
            if not row then return end
            rows[#rows + 1] = row
        end
    end
    return rows
end

local function stableRows()
    local pets = ns.Read(ns.Api(C_StableInfo, "GetStabledPets"), "table")
    if not pets then return legacy() end
    local rows = {}
    for slot, entry in pairs(pets) do
        if not ns.Integer(slot, 1, maximum) or not ns.Value(entry, "table") or #rows >= maximum then return end
        local name = ns.Value(entry.name, "string") or ns.Value(entry.petName, "string")
        local family = ns.Value(entry.familyName, "string") or ns.Value(entry.petFamilyName, "string")
        local level = ns.Value(entry.level, "number") or ns.Value(entry.petLevel, "number")
        local row = pet(name, family, level)
        if not row then return end
        row.loyalty = ns.Plain(entry.loyalty, 96)
        row.happiness = ns.Integer(entry.happiness, 1, 3)
        rows[#rows + 1] = { slot = slot, pet = row }
    end
    table.sort(rows, function(left, right) return left.slot < right.slot end)
    for index, entry in ipairs(rows) do rows[index] = entry.pet end
    return rows
end

local function stable()
    if not stableOpen or not hunterReady() then return end
    local now, rows = ns.Now(), stableRows()
    if now and rows then store("stable", { at = now, pets = rows }, now) end
end

ns.ObserveEvent(section, "PET_STABLE_SHOW", function() stableOpen = true; stable(); active() end)
ns.ObserveEvent(section, "PET_STABLE_UPDATE", stable)
ns.ObserveEvent(section, "PET_STABLE_CLOSED", function() stableOpen = false end)
ns.ObserveEvent(section, "PLAYER_ENTERING_WORLD", function() stableOpen = false end)
ns.Observe(section, active, "PLAYER_LOGIN", "UNIT_HAPPINESS", "PET_BAR_UPDATE")
ns.ObserveEvent(section, "UNIT_PET", function(unit)
    if ns.Value(unit, "string") == "player" then active() end
end)
ns.ObserveEvent(section, "UNIT_LEVEL", function(unit)
    if ns.Value(unit, "string") == "pet" then active() end
end)
