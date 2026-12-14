local _, ns = ...

-- Rested XP reuses the played-time rows and their existing count, byte and cleanup budgets.
ns.PlayedTimeSnapshotLimit = 200

local function tableValue(value) return ns.Value(value, "table") end

function ns.ObservationIsOlder(value, cutoff)
    local at = ns.Integer(value, 1, 253402300799)
    return at ~= nil and at < cutoff
end

local function list(value) return tableValue(value) or {} end

local function fields(...)
    local keys = { ... }
    return function(section)
        local count = 0
        for _, key in ipairs(keys) do count = count + #list(section[key]) end
        return count
    end
end

local function storageCount(section)
    -- A bag-family mask and bag binding/window evidence stay in their existing rows.
    -- The section byte budget includes the optional two-scalar window object.
    return #list(section.items) + #list(list(section.capacity).containers)
end

local function nested(parent, child, grandchildren)
    return function(section)
        local rows = list(section[parent])
        local count = #rows
        for _, row in ipairs(rows) do
            local children = list(list(row)[child])
            count = count + #children
            if grandchildren then
                for _, entry in ipairs(children) do count = count + #list(list(entry)[grandchildren]) end
            end
        end
        return count
    end
end

local countRecipeVendors = nested("vendors", "items")
local countMerchants = nested("merchants", "items")
local function vendorCount(section) return countRecipeVendors(section) + countMerchants(section) end

local function progressionCount(section)
    return (tableValue(section.legacyPoints) and 1 or 0) + (tableValue(section.wellRested) and 1 or 0)
        + #list(list(section.challenges).rows) + #list(list(section.libraryBooks).rows)
end

local function mapCount(rows)
    local count = 0
    for _ in pairs(list(rows)) do count = count + 1 end
    return count
end

local function itemSetCount(section)
    local count = 0
    for _, set in ipairs(list(section.sets)) do
        set = list(set)
        count = count + 1 + #list(set.members) + #list(set.bonuses) + #list(set.pieces)
    end
    return count
end

local sectionOrder = {
    "bags", "bank", "guildBank", "equipment", "itemSetProgress", "repairQuote", "money", "currencies", "stats", "talents", "specSnapshot", "professions", "professionSkillLines", "weaponSkillLines", "recipes", "recipeBands", "recipeVendorSightings", "mail", "outgoingMail", "ownMailTransfers",
    "auctionMail", "auctions", "auctionPosts", "lockouts", "worldBuffs", "activeBuffs", "personalWorldBuffs", "questItemNeeds", "gatheringNodes", "questRewardOffers", "rareSightings", "hunterPets", "disenchantYields", "instanceEntries", "instanceRecaps", "playedTime", "xpGains", "deaths", "playSessions", "quests", "watchedQuests", "repeatableQuests", "trainerVisits", "ownLoot", "reputation",
    "foreverProgression", "pvpProgress", "mounts", "companions", "titles", "toys", "clientBuild", "realmClock", "hearth", "flightMaps", "addonCost", "observerErrors",
}
local countsBySection = {
    itemSetProgress = itemSetCount,
    bags = storageCount, bank = storageCount, equipment = fields("slots", "emptySlots"), flightMaps = nested("maps", "nodes"),
    guildBank = nested("tabs", "stacks"), currencies = fields("currencies"), talents = nested("tabs", "talents"), professions = fields("skills"),
    professionSkillLines = fields("lines"), weaponSkillLines = fields("lines"), recipeVendorSightings = vendorCount,
    -- Attached copper is a scalar in each capped inbox summary; the section byte budget also covers it.
    recipes = nested("books", "recipes", "reagents"), recipeBands = nested("scans", "readings"), mail = fields("items", "mails"), auctionMail = fields("records", "returns"),
    outgoingMail = nested("records", "items"), ownMailTransfers = nested("records", "items"),
    auctions = fields("listings"), auctionPosts = fields("posts"), lockouts = fields("instances"), worldBuffs = fields("buffs"),
    activeBuffs = fields("buffs"), personalWorldBuffs = fields("rows"),
    questItemNeeds = fields("rows"),
    gatheringNodes = fields("rows"),
    questRewardOffers = fields("rows"),
    rareSightings = fields("rows"), hunterPets = function(section) return (tableValue(section.active) and 1 or 0) + #list(list(section.stable).pets) end, disenchantYields = fields("rows"), instanceEntries = fields("entries"), instanceRecaps = fields("rows"), playedTime = fields("snapshots"), xpGains = fields("spans"), deaths = fields("records"), playSessions = nested("receipts", "reputation"), quests = fields("active", "activeNames", "completed"),
    ownLoot = fields("rows"), trainerVisits = nested("visits", "services"), watchedQuests = fields("rows"), repeatableQuests = fields("rows"), observerErrors = fields("rows"),
    reputation = fields("factions", "standings"), foreverProgression = progressionCount, mounts = fields("ownedMountJournalIds"),
    companions = fields("ids"), titles = fields("ids"), toys = fields("ids"),
}
local rootOrder = { "items", "lootLog", "journal", "sessions", "eventCalendar", "apiCapabilities" }
local clientFields = { eventCalendar = "observedAt", apiCapabilities = "lastSeenAt" }

function ns.StorageCounts()
    local db, counts, present = ns.db, {}, {}
    if not db then return counts, present end
    counts.identity = mapCount(db.characters)
    counts.items = mapCount(list(db.items).byId)
    counts.lootLog = ns.Integer(list(db.lootLog).rows, 0) or mapCount(list(db.lootLog).windows)
    counts.journal, counts.sessions = #list(db.journal), #list(db.sessions)
    counts.activeSession = tableValue(db.activeSession) and 1 or 0
    for name in pairs(clientFields) do counts[name] = #list(list(db[name]).rows) end
    for _, name in ipairs(rootOrder) do present[name] = counts[name] > 0 end
    present.items = db.items ~= nil
    for _, character in pairs(db.characters) do
        for _, name in ipairs(sectionOrder) do
            local section = tableValue(list(list(character).sections)[name])
            if section then
                local count = countsBySection[name]
                local entries = count and count(section) or 1
                counts[name] = (counts[name] or 0) + entries
                if name ~= "playedTime" or entries > 0 then present[name] = true end
            end
        end
    end
    return counts, present
end

local function retain(rows, cutoff, field, canRemove)
    local kept, changed = {}, false
    for _, row in ipairs(rows) do
        if (not canRemove or canRemove(list(row))) and ns.ObservationIsOlder(list(row)[field], cutoff) then
            changed = true
        else
            kept[#kept + 1] = row
        end
    end
    if changed then return kept end
end

local function copy(section)
    local result = {}
    for key, value in pairs(section) do result[key] = value end
    return result
end

local logFields = {
    auctionPosts = { "posts", "postedAt" },
    playSessions = { "receipts", "endedAt" }, personalWorldBuffs = { "rows", "at" }, questRewardOffers = { "rows", "at" }, gatheringNodes = { "rows", "at" }, disenchantYields = { "rows", "at" }, rareSightings = { "rows", "at" }, instanceRecaps = { "rows", "exitedAt", "enteredAt" }, instanceEntries = { "entries", "enteredAtServer", "enteredAtUtc" },
    playedTime = { "snapshots", "at" }, xpGains = { "spans", "endedAt", "startedAt" }, recipes = { "books", "observedAt" }, recipeBands = { "scans", "observedAt" },
    ownLoot = { "rows", "at" }, trainerVisits = { "visits", "at" }, watchedQuests = { "rows", "at" },
    deaths = { "records", "at" }, outgoingMail = { "records", "sentAt" }, flightMaps = { "maps", "observedAt" },
    guildBank = { "tabs", "observedAt" }, observerErrors = { "rows", "lastAt" }, ownMailTransfers = { "records", "completedAt" } }

local function pruneRows(name, section, cutoff)
    local fields = logFields[name]
    local rows = list(section[fields[1]])
    local kept = {}
    for _, row in ipairs(rows) do
        local entry = list(row)
        local at = entry[fields[2]] or (fields[3] and entry[fields[3]])
        if not ns.ObservationIsOlder(at, cutoff) then kept[#kept + 1] = row end
    end
    if #kept == #rows then return false end
    if #kept == 0 and name ~= "playedTime" then return true end
    local replacement = copy(section)
    replacement[fields[1]] = kept
    return true, replacement
end

local function pruneVendorSightings(section, cutoff)
    local vendors, merchants = list(section.vendors), list(section.merchants)
    local keptVendors, keptMerchants = retain(vendors, cutoff, "at"), retain(merchants, cutoff, "at")
    if not keptVendors and not keptMerchants then return false end
    if #(keptVendors or vendors) == 0 and #(keptMerchants or merchants) == 0 then return true end
    local replacement = copy(section)
    replacement.vendors = keptVendors or section.vendors
    replacement.merchants = keptMerchants or section.merchants
    return true, replacement
end

local function pruneAuctionMail(section, cutoff, now)
    -- Keep still-matchable mail for replay deduplication. The expiry estimate can drift slightly.
    local function canRemove(row) return ns.InvoiceExpired(row.expiresAt, now) end
    local records, returns = list(section.records), list(section.returns)
    local invoices = retain(records, cutoff, "firstSeenAt", canRemove)
    local unsold = retain(returns, cutoff, "firstSeenAt", canRemove)
    if not invoices and not unsold then return false end
    if #(invoices or records) == 0 and #(unsold or returns) == 0 then return true end
    local replacement = copy(section)
    replacement.records, replacement.returns = invoices or section.records, unsold or section.returns
    return true, replacement
end

local function pruneQuests(section, cutoff)
    local active = ns.ObservationIsOlder(section.activeObservedAt, cutoff)
    local completed = ns.ObservationIsOlder(section.completedObservedAt, cutoff)
    if not (active or completed) then return false end
    local replacement = copy(section)
    if active then replacement.active, replacement.activeNames, replacement.activeObservedAt = nil, nil, nil end
    if completed then replacement.completed, replacement.completedObservedAt = nil, nil end
    if replacement.active or replacement.completed then return true, replacement end
    return true
end

local progressionFields = { "legacyPoints", "wellRested", "challenges", "libraryBooks" }
local function pruneProgression(section, cutoff)
    local replacement, changed, kept = copy(section), false, false
    for _, key in ipairs(progressionFields) do
        if ns.ObservationIsOlder(list(section[key]).observedAt, cutoff) then
            replacement[key], changed = nil, true
        elseif replacement[key] then
            kept = true
        end
    end
    return changed, kept and replacement or nil
end

local function removeSection(name, section, cutoff, now)
    if (name == "pvpProgress" or name == "observerErrors" or name == "recipeBands" or name == "itemSetProgress" or name == "playSessions") and section.version ~= 1 then return false end
    if not cutoff then
        if name ~= "playedTime" then return true end
        if section.version ~= 1 or #list(section.snapshots) == 0 then return false end
        local replacement = copy(section)
        replacement.snapshots = {} -- Keep the per-character high-water mark even after clearing all rows.
        return true, replacement
    end
    if (name == "playedTime" or name == "instanceEntries" or name == "questItemNeeds" or name == "gatheringNodes" or name == "questRewardOffers" or name == "rareSightings" or name == "hunterPets" or name == "disenchantYields" or name == "instanceRecaps" or name == "xpGains" or name == "deaths" or name == "trainerVisits" or name == "ownLoot" or name == "ownMailTransfers" or name == "recipeVendorSightings" or name == "professionSkillLines" or name == "weaponSkillLines" or name == "watchedQuests" or name == "foreverProgression" or name == "outgoingMail" or name == "repairQuote") and section.version ~= 1 then return false end
    if (name == "realmClock" or name == "flightMaps" or name == "guildBank" or name == "activeBuffs" or name == "personalWorldBuffs" or name == "repeatableQuests") and section.version ~= 1 then return false end
    if name == "recipes" and section.version ~= nil and section.version ~= 1 and section.version ~= 2 then return false end
    if name == "auctionMail" then
        if section.version and section.version ~= 1 and section.version ~= 2 then return false end
        return pruneAuctionMail(section, cutoff, now)
    end
    if name == "recipeVendorSightings" then return pruneVendorSightings(section, cutoff) end
    if logFields[name] then return pruneRows(name, section, cutoff) end
    if name == "quests" then return pruneQuests(section, cutoff) end
    if name == "foreverProgression" then return pruneProgression(section, cutoff) end
    return ns.ObservationIsOlder(section.observedAt, cutoff)
end

local function removeCharacterSections(name, cutoff, now)
    local changed = false
    for key, character in pairs(ns.db.characters) do
        local section = tableValue(list(list(character).sections)[name])
        if section then
            local removed, replacement = removeSection(name, section, cutoff, now)
            if removed then
                if not cutoff and name == "auctionMail" then ns.RememberClearedInvoices(key, section, now) end
                ns.ShrinkStoredSection(key, name, replacement)
                changed = true
                if key == ns.characterKey and name == "quests" then ns.InvalidateQuestHistory() end
            end
        end
    end
    return changed
end

function ns.PruneOutgoingMail()
    local now = ns.Now()
    if now and removeCharacterSections("outgoingMail", ns.OutgoingMailCutoff(now), now) then ns.Touch() end
end

ns.ObserveEvent("outgoingMail", "PLAYER_LOGIN", ns.PruneOutgoingMail)

local function removeClientRows(name, cutoff, field)
    local section = tableValue(ns.db[name])
    if not section then return false end
    if not cutoff then
        ns.db[name] = nil
        return true
    end
    if section.version ~= 1 then return false end
    local kept = retain(list(section.rows), cutoff, field)
    if not kept then return false end
    ns.db[name] = #kept > 0 and { version = 1, rows = kept } or nil
    return true
end

local function removeRoot(name, cutoff)
    if clientFields[name] then return removeClientRows(name, cutoff, clientFields[name]) end
    if name == "items" then return ns.RemoveItemObservations(cutoff) end
    if name == "lootLog" then return ns.RemoveLootObservations(cutoff) end
    local rows = list(ns.db[name])
    if #rows == 0 then return false end
    local kept = not cutoff and {} or retain(rows, cutoff, name == "journal" and "at" or "endedAt")
    if not kept then return false end
    ns.db[name] = kept -- The journal's device sequence and any active farm session are separate.
    return true
end

ns.StorageSections, ns.StorageRootSections = sectionOrder, rootOrder
local pruneDays = { [7] = true, [30] = true, [90] = true }

-- Only this fixed allowlist can be changed. No imports, file writes, generated cache access, or fresh captures.
function ns.CleanStorage(name, days)
    if not ns.db or ns.db ~= ForeverAtlasDB or ns.InCombat() then return end
    local now = ns.Now()
    if not now then return end
    local changed = false
    if days then
        if not pruneDays[days] then return end
        local cutoff = now - days * 86400
        for _, section in ipairs(sectionOrder) do
            if removeCharacterSections(section, cutoff, now) then changed = true end
        end
        for _, section in ipairs(rootOrder) do
            if removeRoot(section, cutoff) then changed = true end
        end
    else
        for _, section in ipairs(sectionOrder) do
            if section == name then
                changed = removeCharacterSections(name, nil, now)
                break
            end
        end
        for _, section in ipairs(rootOrder) do
            if section == name then
                changed = removeRoot(name)
                break
            end
        end
    end
    if changed then ns.Touch() end
    return changed
end
