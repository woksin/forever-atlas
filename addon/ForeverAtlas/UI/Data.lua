local _, ns = ...
local inventory, indexRevision
local itemNames, nameCount = {}, 0

local function inventoryRow(index, itemId)
    if not index[itemId] then index[itemId] = { owners = {}, crafters = {} } end
    return index[itemId]
end

function ns.Inventory()
    local revision = ns.inventoryRevision or 0
    if inventory and indexRevision == revision then return inventory end
    inventory, indexRevision = {}, revision
    for key, character in pairs(ns.db.characters) do
        local sections = character.sections or {}
        for _, source in ipairs({ "bags", "bank", "mail", "equipment" }) do
            local section = sections[source]
            for _, row in ipairs(section and (section.items or section.slots) or {}) do
                local location = row.location or "equipped:" .. tostring(row.slot)
                local item = inventoryRow(inventory, row.itemId)
                local owner = item.owners[key] or { quantity = 0, locations = {}, groups = {}, partial = false }
                local quantity = row.quantity or 1
                owner.quantity = owner.quantity + quantity
                owner.groups[source] = (owner.groups[source] or 0) + quantity
                owner.locations[#owner.locations + 1] = { label = location, quantity = quantity, at = section.observedAt }
                owner.partial = owner.partial or section.completeness ~= "complete"
                item.owners[key] = owner
            end
        end
        for _, book in ipairs(sections.recipes and sections.recipes.books or {}) do
            for _, recipe in ipairs(book.recipes) do
                if recipe.outputItemId then inventoryRow(inventory, recipe.outputItemId).crafters[key] = true end
            end
        end
    end
    return inventory
end

function ns.GoalApplies(owners, characterId)
    if #owners == 0 then return true end
    for _, owner in ipairs(owners) do
        if owner.characterId == characterId then return true end
    end
    return false
end

function ns.ItemName(id)
    if not itemNames[id] then
        local name = ns.Plain(ns.Read(ns.Api(C_Item, "GetItemNameByID", GetItemInfo), "string", id), 128)
        if name then
            if nameCount >= 4096 then itemNames, nameCount = {}, 0 end
            itemNames[id], nameCount = name, nameCount + 1
        end
    end
    return itemNames[id]
end

function ns.ItemLabel(id) return ns.ItemName(id) or string.format(ns.L.itemFallback, id) end

function ns.SellHintLine(row, generatedAt)
    local strings = ns.L.sellHints
    if not row then return strings.unknown end
    return string.format(strings.row, strings.bands[row.band], row.sellThrough * 100, row.sampleSize, ns.AgendaTime(generatedAt))
end

function ns.Copper(value)
    if value == nil then return ns.L.unknown end
    local absolute = math.abs(value)
    return string.format(ns.L.copperFormat, value < 0 and "-" or "", math.floor(absolute / 10000),
        math.floor(absolute / 100) % 100, absolute % 100)
end

-- A length of time (session elapsed, countdown to a due time), not an age: days and hours, or hh:mm:ss.
function ns.Duration(seconds)
    seconds = math.max(0, seconds)
    if seconds >= 86400 then return string.format(ns.L.durationDays, math.floor(seconds / 86400), math.floor(seconds / 3600) % 24) end
    return string.format("%02d:%02d:%02d", math.floor(seconds / 3600), math.floor(seconds / 60) % 60, seconds % 60)
end

-- An age as the app's formatRelative says it: the largest whole unit (days, hours, minutes), "just now" under a minute.
function ns.RelativeAge(seconds)
    local text = ns.L.relativeAge
    seconds = math.max(0, seconds)
    if seconds >= 86400 then return string.format(text.past, math.floor(seconds / 86400), text.day) end
    if seconds >= 3600 then return string.format(text.past, math.floor(seconds / 3600), text.hour) end
    if seconds >= 60 then return string.format(text.past, math.floor(seconds / 60), text.minute) end
    return text.justNow
end

-- An age from a timestamp, in the same wording as ns.RelativeAge; "unknown" when it cannot be told.
function ns.Age(timestamp)
    local now = ns.Now()
    if not timestamp or not now or timestamp > now then return ns.L.ageUnknown end
    return ns.RelativeAge(now - timestamp)
end

function ns.CharacterLabel(key)
    local character = ns.db.characters[key]
    if not character then return ns.L.unknownCharacter end
    return character.name .. (key == ns.characterKey and ns.L.currentSuffix or "")
end

function ns.ShortLocations(owner)
    local parts = {}
    for _, source in ipairs({ "bags", "bank", "mail", "equipment" }) do
        if owner.groups[source] then parts[#parts + 1] = ns.L.locationNames[source] .. " " .. owner.groups[source] end
    end
    return table.concat(parts, ", ") .. (owner.partial and ns.L.partialSources or "")
end

function ns.SortedCharacters(source)
    local keys = {}
    for key in pairs(source or ns.db.characters) do keys[#keys + 1] = key end
    table.sort(keys, function(a, b)
        if a == ns.characterKey then return b ~= a end
        if b == ns.characterKey then return false end
        local first, second = ns.CharacterLabel(a), ns.CharacterLabel(b)
        if first == second then return a < b end
        return first < second
    end)
    return keys
end

function ns.AgendaTime(timestamp)
    return ns.Read(date, "string", ns.L.agendaTimeFormat, timestamp)
        or string.format(ns.L.agendaTimeFallback, tostring(timestamp))
end

function ns.AgendaEvidenceAge(observed, now)
    return observed and observed <= now and ns.RelativeAge(now - observed) or ns.L.loginAgenda.unknownAge
end

function ns.AgendaItemStale(item, now)
    if item.status == "stale" then return true end
    return item.kind == "mail-expiry" and item.evidenceAt ~= nil and now - item.evidenceAt > 3 * 86400
end

function ns.AgendaItemLabel(item)
    local kind = (ns.L.due.kinds or ns.L.agendaKinds)[item.kind]
    if item.kind == "mail-expiry" then return kind end
    return string.format(ns.L.loginAgenda.kindLabel, kind, item.label)
end
