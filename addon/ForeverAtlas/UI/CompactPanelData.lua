local _, ns = ...
local L = ns.L.compactPanel

local function bagCount(itemId)
    local count = ns.LiveBagCount(itemId)
    return count and string.format("%.0f", count) or ns.L.ageUnknown
end

local function cacheAge(generatedAt)
    return string.format(ns.L.loginAgenda.cacheAge, ns.Age(generatedAt))
end

local function unavailable(key)
    local status, generatedAt = ns.CacheSummary(key)
    if status == "expired" then return string.format(L.expired, ns.Age(generatedAt)) end
    return L.unavailable
end

local function agenda()
    local cache, now, characters = ns.AgendaOverview()
    if not cache then return unavailable("agenda") end
    local dates = {}
    for index, item in ipairs(cache.items) do
        if item.at > now and not ns.AgendaItemStale(item, now) then dates[#dates + 1] = index end
    end
    table.sort(dates, function(a, b)
        local first, second = cache.items[a].at, cache.items[b].at
        if first == second then return a < b end
        return first < second
    end)
    if cache.encounterPrep then table.insert(dates, 1, 0) end
    return cacheAge(cache.generatedAt), dates, function(index)
        if index == 0 then return string.format(L.encounterPrep, cache.encounterPrep) end
        local item = cache.items[index]
        local character = item.characterDigest and characters[item.characterDigest]
        local owner = character and character.name or (cache.schema == 2 and ns.L.dataBroker.workspace or L.current)
        return string.format(L.due, owner, ns.AgendaItemLabel(item)),
            string.format(L.dueDetail, ns.AgendaTime(item.at), ns.AgendaEvidenceAge(item.evidenceAt, now))
    end
end

local function restockRow(row)
    return row.name, string.format(L.restockDetail, row.targetQuantity, bagCount(row.itemId))
end

local function planRow(row)
    -- The exported quantity is already a shortfall. Bag stock is context, not a second deduction.
    return row.name, string.format(L.planDetail, row.quantity, bagCount(row.itemId))
end

local function craftRow(step)
    local name = step.name ~= "" and step.name or string.format(ns.L.craftQueueText.recipe, step.recipeId)
    local detail = step.itemId and string.format(L.craftDetail, step.units, bagCount(step.itemId)) or L.unknownOutput
    return string.format(L.craft, name, step.crafts), detail
end

local function routeRow(stop)
    return stop.label, string.format(L.stopDetail, stop.mapId, stop.x * 100, stop.y * 100)
end

local shopping = {
    restock = { read = ns.CachedTargets, key = "targets", list = "restock", row = restockRow },
    plan = { read = ns.CachedShopping, key = "shopping", list = "items", row = planRow },
    craft = { read = ns.CachedCraftQueue, key = "craftQueue", list = "items", row = craftRow },
    route = { read = ns.CachedRoute, key = "route", list = "waypoints", row = routeRow },
}

function ns.CompactPanelContent(tab, section)
    if tab == "agenda" then return agenda() end
    local source = shopping[section]
    local cache = source.read()
    if not cache then return unavailable(source.key) end
    -- Route v1 contains ordered waypoints only, not the items to buy at each stop.
    local age = cacheAge(cache.generatedAt)
    if section == "route" then age = age .. "\n" .. L.routeNote end
    return age, cache[source.list], source.row
end
