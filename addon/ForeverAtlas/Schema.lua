local addonName, ns = ...
local schema = 1
local byteLimit = 12 * 1024 * 1024 -- Leave room under the companion's byte and entry limits.
local journalLimit = 120
local sectionBytes, characterCount, dirty = 0, 0, false
local sizes = {}
local inventorySections = { bags = true, bank = true, mail = true, equipment = true, recipes = true }
local characterToggles = {
    "hideLauncher", "agendaLoginPanel", "raidPrepLoginNotice", "requestPlayedOnLogin", "diagnostics",
    "vendorHelper", "auctionPostHelper", "mailHelper", "mailSummary", "vendorJunk", "vendorRepair",
    "tooltipItemLevel", "questRewards",
}

function ns.RandomToken(prefix, now)
    return string.format("fa-%s-%x%06x%06x", prefix, now, math.random(0, 0xffffff), math.random(0, 0xffffff))
end

function ns.LiveGameBuild()
    if not GetBuildInfo then return end
    local ok, version, build = ns.Call(GetBuildInfo)
    version, build = ns.Plain(version, 32), ns.Plain(build, 32)
    if ok and version and build then return string.format("%s (%s)", version, build) end
end

local function measure(value, depth)
    if type(value) == "string" then return 32 + #value * 2 end
    if type(value) ~= "table" then return 32 end
    if depth > 12 then return byteLimit end
    local bytes = 32
    for key, child in pairs(value) do
        bytes = bytes + 32 + measure(key, depth + 1) + measure(child, depth + 1)
        if bytes > byteLimit then break end
    end
    return bytes
end

-- Use the storage budget's estimate, not a claim about Lua memory or the serialized file size.
function ns.SavedVariablesEstimate()
    local bytes = measure(ns.db, 1)
    if bytes <= byteLimit then return bytes end
end

local function equal(a, b)
    if type(a) ~= "table" or type(b) ~= "table" then return a == b end
    for key, value in pairs(a) do
        if not equal(value, b[key]) then return false end
    end
    for key in pairs(b) do
        if a[key] == nil then return false end
    end
    return true
end

local function newDatabase(now)
    return {
        schema = schema, characters = {}, exportGeneration = 0, exportedAt = now,
        accountToken = ns.RandomToken("account", now), deviceId = ns.RandomToken("dev", now),
    }
end

local function normalizeCharacterSettings()
    local saved = ns.Value(ForeverAtlasCharacterSettings, "table") or {}
    local settings = { enabled = ns.Value(saved.enabled, "boolean") == true or nil, tooltips = {} }
    for _, key in ipairs(characterToggles) do settings[key] = ns.Value(saved[key], "boolean") end
    local scale = ns.Value(saved.scale, "number")
    if scale and scale >= 0.65 and scale <= 1.25 then settings.scale = scale end
    settings.vendorRepairLimitGold = ns.Integer(saved.vendorRepairLimitGold, 0, 100)
    local tooltips = ns.Value(saved.tooltips, "table") or {}
    for _, module in ipairs(ns.tooltipOrder) do
        settings.tooltips[module[1]] = ns.Value(tooltips[module[1]], "boolean")
    end
    ForeverAtlasCharacterSettings = settings
end

function ns.CharacterSettingsEnabled()
    return ForeverAtlasCharacterSettings.enabled == true
end

function ns.SetCharacterSettingsEnabled(enabled)
    ForeverAtlasCharacterSettings.enabled = enabled or nil
end

local function setting(source, key, module)
    if module then return source[key][module] end
    return source[key]
end

function ns.Setting(key, module, accountOnly)
    if not accountOnly and ns.CharacterSettingsEnabled() then
        local override = setting(ForeverAtlasCharacterSettings, key, module)
        if override ~= nil then return override end
    end
    return setting(ns.db.settings, key, module)
end

local function tooltipDefault(module)
    return module ~= "lastTrade"
end

function ns.TooltipEnabled(module, accountOnly)
    local value = ns.Value(ns.Setting("tooltips", module, accountOnly), "boolean")
    if value == nil then return tooltipDefault(module) end
    return value
end

function ns.SetSetting(key, value, module, accountOnly)
    local characterOnly = not accountOnly and ns.CharacterSettingsEnabled()
    local target = characterOnly and ForeverAtlasCharacterSettings or ns.db.settings
    -- Keep explicit booleans for character overrides; preserve the sparse account defaults.
    if module then
        if not characterOnly and value == tooltipDefault(module) then value = nil end
        target[key][module] = value
    else
        if not characterOnly and value == false then value = nil end
        target[key] = value
    end
end

function ns.Initialize()
    local now = ns.Now()
    if not now then return false end
    if ForeverAtlasDB == nil then ForeverAtlasDB = newDatabase(now) end
    local db = ns.Value(ForeverAtlasDB, "table")
    if not db or db.schema ~= schema or type(db.characters) ~= "table"
        or not ns.Plain(db.deviceId, 128) or not ns.Plain(db.accountToken, 128)
        or not ns.Integer(db.exportGeneration, 0, 2147483646) then
        return false
    end
    local version = ns.Read(ns.Api(C_AddOns, "GetAddOnMetadata", GetAddOnMetadata), "string", addonName, "Version")
    local build = ns.LiveGameBuild() or "Unknown"
    dirty = db.addonVersion ~= (version or "0.2.28") or db.gameBuild ~= build
    db.addonVersion, db.gameBuild = version or "0.2.28", build
    db.settings = type(db.settings) == "table" and db.settings or {}
    db.settings.disabled = type(db.settings.disabled) == "table" and db.settings.disabled or {}
    db.settings.tooltips = type(db.settings.tooltips) == "table" and db.settings.tooltips or {}
    normalizeCharacterSettings()
    db.journal = type(db.journal) == "table" and db.journal or {}
    db.sessions = type(db.sessions) == "table" and db.sessions or {}
    sectionBytes, characterCount, sizes = 0, 0, {}
    for key, character in pairs(db.characters) do
        characterCount = characterCount + 1
        sizes[key] = {}
        if type(character) == "table" and type(character.sections) == "table" then
            for name, section in pairs(character.sections) do
                local bytes = measure(section, 1)
                sizes[key][name] = bytes
                sectionBytes = sectionBytes + bytes
            end
        end
    end
    ns.db = db
    ns.InitializeOwnMailRoster()
    return true
end

function ns.Touch()
    dirty = true
    ns.revision = (ns.revision or 0) + 1
end

function ns.Enabled(category)
    local disabled = ns.db.settings.disabled
    return not disabled.identity and not disabled[category]
end

function ns.Journal(kind, category, characterKey)
    local now = ns.Now()
    if not now then return end
    local journal = ns.db.journal
    while #journal >= journalLimit do table.remove(journal, 1) end
    ns.db.journalSequence = (ns.db.journalSequence or 0) + 1
    table.insert(journal, { sequence = ns.db.journalSequence, kind = kind, category = category, at = now,
        characterKey = characterKey or ns.characterKey })
    ns.Touch()
end

function ns.SetCapabilities(flags)
    if not equal(ns.db.capabilities, flags) then
        ns.db.capabilities = flags
        ns.Touch()
    end
end

function ns.SetCharacter(key, fields)
    local character = ns.db.characters[key]
    if type(character) ~= "table" then
        if characterCount >= 200 then ns.limitReached = true; return end
        character = { sections = { bank = { completeness = "unknown" } } }
        ns.db.characters[key] = character
        characterCount = characterCount + 1
        sizes[key] = {}
        ns.Journal("character", "identity", key)
    end
    if type(character.sections) ~= "table" then character.sections = {} end
    for _, field in ipairs({ "name", "class", "race", "level", "faction", "region", "ruleset", "observedAt" }) do
        character[field] = fields[field]
    end
    ns.characterKey, ns.character = key, character
    ns.Touch()
end

-- Timed logs can use the same clock reading for the section and its newest record.
function ns.SetSection(name, section, category, observedAt)
    if not ns.character or not ns.Enabled(category or name) then return end
    local now = observedAt or ns.Now()
    if not now then return end
    local sections, storedSizes = ns.character.sections, sizes[ns.characterKey]
    local oldSection = sections[name]
    local oldBytes = storedSizes[name] or 0
    section.observedAt = oldSection and oldSection.observedAt
    local changed = not equal(section, oldSection)
    local refreshed = section.observedAt ~= now
    section.observedAt = now
    if ns.ObservePlayReceiptSection and (name == "bags" or name == "equipment" or name == "reputation") then
        ns.RunObserver("playSessions", ns.ObservePlayReceiptSection, name, section, now)
    end
    local newBytes = measure(section, 1)
    if sectionBytes - oldBytes + newBytes > byteLimit and newBytes > oldBytes then
        ns.limitReached = true
        if ns.SessionObservation then ns.SessionObservation(name) end
        return
    end
    sectionBytes = sectionBytes - oldBytes + newBytes
    storedSizes[name], sections[name] = newBytes, section
    if (changed or refreshed) and inventorySections[name] then
        ns.inventoryRevision = (ns.inventoryRevision or 0) + 1
    end
    if ns.SessionObservation then ns.SessionObservation(name, section) end
    if changed then ns.Journal("observation", name) else ns.Touch() end
    if ns.ObserveItemInfo and name ~= "observerErrors" then ns.RunObserver("items", ns.ObserveItemInfo, name, section, now) end
end

-- Cleanup keeps the original observation time; deletion is not a new observation.
function ns.ShrinkStoredSection(key, name, replacement)
    local sections, storedSizes = ns.db.characters[key].sections, sizes[key]
    local oldBytes = storedSizes[name] or 0
    local newBytes = replacement and measure(replacement, 1) or 0
    sectionBytes = sectionBytes - oldBytes + newBytes
    storedSizes[name], sections[name] = replacement and newBytes or nil, replacement
    if inventorySections[name] then ns.inventoryRevision = (ns.inventoryRevision or 0) + 1 end
end

function ns.SealExport(manual)
    local now = ns.Now()
    if not now or not next(ns.db.characters) then return false end
    if ns.PruneOutgoingMail then ns.RunObserver("outgoingMail", ns.PruneOutgoingMail) end
    pcall(ns.FlushObserverErrors)
    if manual or dirty then
        ns.db.exportGeneration = ns.db.exportGeneration + 1
        ns.db.exportedAt = now
        dirty = false
    end
    return true
end

function ns.Reset()
    local now = ns.Now()
    if not now then return end
    ns.ClearScanQueue()
    local settings = ns.db.settings
    settings.clearedAuctionInvoices = nil
    ForeverAtlasDB = newDatabase(now)
    ForeverAtlasDB.settings = settings
    ForeverAtlasCharacterToken = nil
    ns.characterKey, ns.character, ns.captureFailed, ns.limitReached = nil, nil, nil, nil
    ns.inventoryRevision = (ns.inventoryRevision or 0) + 1
    ns.Initialize()
    ns.ResetObserverErrors()
    ns.SetCapabilities(ns.capabilities)
    if ns.ResetSession then ns.ResetSession() end
    if ns.ClearPlayersMet then ns.ClearPlayersMet() end
    ns.QueueCategory("identity")
    for _, category in ipairs({ "bags", "equipment", "itemSetProgress", "money", "hearth", "currencies", "stats", "quests", "mounts", "companions", "titles", "toys", "talents", "specSnapshot", "reputation", "lockouts", "worldBuffs", "activeBuffs", "clientBuild", "realmClock", "foreverProgression" }) do
        ns.QueueCategory(category)
    end
    if ns.RefreshUI then ns.RefreshUI() end
end
