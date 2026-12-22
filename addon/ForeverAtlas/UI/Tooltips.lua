local _, ns = ...
local L = ns.L
local hooked = false
local legacy = setmetatable({}, { __mode = "k" })

local function allowed(module)
    return ns.TooltipEnabled(module) and not ns.TooltipDeferral(module)
end

local function appendStock(lines, item)
    local text = L.tooltipText
    local owners = ns.SortedCharacters(item.owners)
    if #owners == 0 then return end
    local total = 0
    for _, owner in pairs(item.owners) do total = total + owner.quantity end
    lines[#lines + 1] = string.format(text.observedTotal, total)
    for i = 1, math.min(6, #owners) do
        local key, owner = owners[i], item.owners[owners[i]]
        lines[#lines + 1] = string.format(text.owner, ns.CharacterLabel(key), owner.quantity, ns.ShortLocations(owner))
    end
    if #owners > 6 then lines[#lines + 1] = text.moreLocations end
end

local alsoOnLocations = { "bags", "bank", "mail", "auction" }
local function appendAlsoOn(lines, itemId)
    local owners, names, now, lifetime = ns.CachedAlsoOn(itemId)
    if not owners then return end
    local current = ns.Plain(ns.Read(UnitName, "string", "player"), 192)
    if not current then return end
    current = current:lower()
    local shown = 0
    for _, owner in ipairs(owners) do
        local name = names[owner.characterIndex]
        local age = now - owner.observedAt
        if name:lower() ~= current and age >= 0 and age <= lifetime then
            local counts = {}
            for _, location in ipairs(alsoOnLocations) do
                if owner[location] then counts[#counts + 1] = string.format(L.tooltipAlsoOn.locations[location], owner[location]) end
            end
            lines[#lines + 1] = string.format(L.tooltipAlsoOn.row, name, table.concat(counts, ", "), ns.RelativeAge(age))
            shown = shown + 1
            if shown == 4 then return end
        end
    end
end

local function appendCrafters(lines, item)
    local names, keys = {}, ns.SortedCharacters(item.crafters)
    for i = 1, math.min(#keys, 6) do names[#names + 1] = ns.CharacterLabel(keys[i]) end
    if #names > 0 then lines[#lines + 1] = string.format(L.tooltipText.crafters, table.concat(names, ", "), #keys > 6 and " …" or "") end
end

local function appendAdvice(lines, advice, itemId)
    local row = advice and advice.items[itemId]
    if not row then return end
    local before, text = #lines, L.tooltipText
    if row.vendorCopper and allowed("vendor") then lines[#lines + 1] = string.format(text.vendor, ns.Copper(row.vendorCopper)) end
    if row.marketNetCopper and allowed("market") then lines[#lines + 1] = string.format(text.market, ns.Copper(row.marketNetCopper)) end
    if row.disenchantCopper and allowed("de") then lines[#lines + 1] = string.format(text.disenchant, ns.Copper(row.disenchantCopper)) end
    if allowed("transfer") then
        if row.transfer then lines[#lines + 1] = string.format(text.transfer, row.transfer) end
        if row.reservation then lines[#lines + 1] = string.format(text.reserved, row.reservation) end
    end
    if row.upgrade and allowed("upgrade") then
        lines[#lines + 1] = string.format(text.upgrade, row.upgradeConfidence, row.upgrade)
    end
    if #lines > before then
        lines[#lines + 1] = string.format(text.cache, advice.scope.market, advice.source, ns.Age(advice.issuedAt))
    end
end

local indexed = setmetatable({}, { __mode = "k" })
local empty = {}

local function indexRow(index, row, template)
    local rows = index[row.itemId] or {}
    rows[#rows + 1] = { row = row, template = template }
    index[row.itemId] = rows
end

local function rowsFor(cache, itemId, raidPrep)
    if not cache then return empty end
    local index = indexed[cache]
    if not index then
        index = {}
        for _, row in ipairs(cache.items) do
            if not raidPrep then
                indexRow(index, row)
            elseif not row.raid or not row.raid.cancelled then
                for _, item in ipairs(row.items) do indexRow(index, item, row.templateName) end
            end
        end
        indexed[cache] = index
    end
    return index[itemId] or empty
end

local function appendShoppingNeed(lines, itemId)
    local cache = ns.CachedShopping()
    for _, entry in ipairs(rowsFor(cache, itemId)) do
        local item = entry.row
        local remaining, live = ns.ShoppingRemaining(item)
        if remaining > 0 then
            local plan = L.tooltipShoppingPlans[item.source]
            lines[#lines + 1] = string.format(live and L.tooltipShoppingLeft or L.tooltipShoppingExported,
                plan, remaining, ns.Age(cache.generatedAt))
        end
    end
end

local function appendSellAdvice(lines, itemId)
    local cache = ns.CachedSell()
    for _, entry in ipairs(rowsFor(cache, itemId)) do
        local row = entry.row
        local detail = row.reason or ns.Copper(row.unitCopper)
        local label = string.format(L.tooltipSellActions[row.action], row.quantity, detail, ns.Age(cache.generatedAt))
        if row.reasonCode then label = label .. " · " .. L.sellReasons[row.reasonCode] end
        lines[#lines + 1] = label
    end
end

local function appendTargets(lines, itemId)
    local cache = ns.CachedTargets()
    if not cache then return end
    for _, row in ipairs(cache.restock) do
        if row.itemId == itemId then
            local bags = ns.LiveBagCount(itemId)
            local line = bags and string.format(L.tooltipRestockBags, row.targetQuantity, bags)
                or string.format(L.tooltipRestockTarget, row.targetQuantity)
            lines[#lines + 1] = string.format(L.tooltipNeededFor, line, ns.Age(cache.generatedAt))
            break
        end
    end
    local count = 0
    for _, row in ipairs(cache.drops) do
        if row.itemId == itemId then
            count = count + 1
            if count > 3 then
                lines[#lines + 1] = L.tooltipMoreDropTargets
                break
            end
            local line = string.format(L.tooltipDropAttempts, row.attempts)
            if row.userEstimatedChance then
                line = line .. string.format(L.tooltipDropEstimate, row.userEstimatedChance * 100)
            end
            lines[#lines + 1] = line
        end
    end
end

local itemNeedsIndex = setmetatable({}, { __mode = "k" })

local function cachedItemNeeds(cache, itemId)
    local index = itemNeedsIndex[cache]
    if not index then
        index = {}
        for _, goal in ipairs(cache.goals) do
            if goal.itemId and (goal.state == "Open" or goal.state == "Unknown") and goal.shortfall ~= 0 then
                indexRow(index, goal, L.tooltipNeedGoal)
            end
        end
        for _, row in ipairs(cache.itemNeeds or empty) do
            local label = row.name and string.format(L.tooltipNeedProduction, row.name)
                or (row.kind == "keep" and L.tooltipNeedKeep or L.tooltipNeedPlan)
            indexRow(index, row, label)
        end
        itemNeedsIndex[cache] = index
    end
    return index[itemId] or empty
end

local function questNeeds(itemId, add)
    if not ns.character or not ns.Enabled("questItemNeeds") or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local section = ns.Value(ns.character.sections.questItemNeeds, "table")
    local observed = section and ns.Integer(section.observedAt, 1, 253402300799)
    local now = ns.Now()
    if not observed or not now or observed > now or now - observed > 86400 then return end
    local age, seen = ns.Age(observed), {}
    for _, value in ipairs(ns.Value(section.rows, "table") or empty) do
        local row = ns.Value(value, "table")
        local unfinished = row and ns.Value(row.finished, "boolean") == false
        if unfinished and ns.Integer(row.itemId, 1) == itemId then
            local title = ns.Plain(row.questTitle, 256)
            if title and not seen[title] then
                seen[title] = true
                if not add(string.format(L.tooltipNeedQuest, title), age) then return end
            end
        end
    end
end

local function appendItemNeeds(lines, itemId)
    local expanded = ns.Read(IsShiftKeyDown, "boolean") == true
    local limit, seen = #lines + (expanded and 10 or 4), {}
    local function add(label, age)
        if seen[label] then return true end
        if #lines >= limit then
            lines[#lines + 1] = not expanded and type(IsShiftKeyDown) == "function" and L.tooltipItemNeedsExpand or L.tooltipItemNeedsMore
            return false
        end
        seen[label] = true
        lines[#lines + 1] = string.format(L.tooltipNeededFor, label, age)
        return true
    end
    local cache = ns.CachedGoals()
    if cache then
        local age = ns.Age(cache.generatedAt)
        for _, entry in ipairs(cachedItemNeeds(cache, itemId)) do
            local label = entry.row.measure and string.format(entry.template, entry.row.name) or entry.template
            if not add(label, age) then return end
        end
    end
    questNeeds(itemId, add)
end

local function appendRaidNeeds(lines, itemId, limit)
    local cache = ns.CachedRaidPrep()
    local rows = rowsFor(cache, itemId, true)
    if #rows == 0 then return end
    local stock, bank = ns.RaidPrepStock(itemId)
    local age = ns.Age(cache.generatedAt)
    for _, entry in ipairs(rows) do
        local item = entry.row
        local remaining = stock and math.max(0, item.requiredQuantity - stock)
        if remaining ~= 0 then
            if #lines >= limit then return true end
            if remaining then
                lines[#lines + 1] = string.format(bank and L.tooltipRaidLeftBank or L.tooltipRaidLeftBags,
                    entry.template, remaining, age)
            else
                lines[#lines + 1] = string.format(L.tooltipRaidRequired, entry.template, item.requiredQuantity, age)
            end
        end
    end
end

local function appendCacheNeeds(lines, itemId)
    local first = #lines
    if allowed("shoppingNeeds") then appendShoppingNeed(lines, itemId) end
    if allowed("sellAdvice") then
        appendSellAdvice(lines, itemId)
        lines[#lines + 1] = ns.SellHintLine(ns.CachedSellHint(itemId))
    end
    if not allowed("raidPrepNeeds") then return end
    local expanded = ns.Read(IsShiftKeyDown, "boolean") == true
    -- Leave room for at least one raid assignment, even with one Shopping row and all three Sell actions.
    local limit = math.max(#lines + 1, first + (expanded and 10 or 4))
    if appendRaidNeeds(lines, itemId, limit) then
        lines[#lines + 1] = not expanded and type(IsShiftKeyDown) == "function" and L.tooltipNeedsExpand or L.tooltipNeedsMore
    end
end

local function appendBestUse(tooltip, use, age)
    if not use then return end
    local text = L.tooltipPrices.bestUse
    local since = ns.RelativeAge(age)
    local line = use.kind == "craft" and string.format(text.craft, use.recipeName, ns.Copper(use.gainCopper), since)
        or string.format(text[use.kind], since)
    ns.Call(tooltip.AddLine, tooltip, line, 0.84, 0.89, 0.94, true)
end

local trendArrows = { [-1] = "↓", [0] = "→", [1] = "↑" }

local function appendTooltipPrice(tooltip, itemId)
    if not allowed("tooltipPrices") then return end
    local row, freshness, use, generatedAt, trend = ns.CachedTooltipPrice(itemId)
    if not row then return end
    local now = ns.Integer(ns.Read(time, "number"), 1, 253402300799)
    if not now or row.observedAt > now then return end
    local age = now - row.observedAt
    local text = L.tooltipPrices
    local scans = string.format(row.scans == 1 and text.scan or text.scans, row.scans)
    local days = string.format(row.days == 1 and text.day or text.days, row.days)
    local depth = string.format(text.depth, scans, days)
    if row.warmingUp then depth = string.format(text.warming, depth) end
    local stale = age > freshness
    local line = string.format(stale and text.stale or text.current, ns.Copper(row.copper),
        ns.RelativeAge(age), text.sources[row.source], depth)
    if trend then line = line .. string.format(text.trend, trendArrows[trend]) end
    if stale then
        ns.Call(tooltip.AddLine, tooltip, line, 0.63, 0.63, 0.63, true)
    else
        ns.Call(tooltip.AddLine, tooltip, line, 0.84, 0.89, 0.94, true)
    end
    appendBestUse(tooltip, use, now - generatedAt)
end

local function appendLastTrade(lines, itemId)
    if not allowed("lastTrade") then return end
    local row, now = ns.CachedLastTrade(itemId)
    local text = L.tooltipLastTrade
    if not row then
        lines[#lines + 1] = text.none
        return
    end
    local day = ns.Read(date, "string", text.dateFormat, row.recordedAt) or L.ageUnknown
    lines[#lines + 1] = string.format(text[row.kind], ns.Copper(row.unitCopper), day, ns.RelativeAge(now - row.recordedAt))
end

local function annotate(tooltip, itemId)
    if not ns.db or not itemId or ns.InCombat() or not ns.Enabled("identity") then return end
    if tooltip ~= GameTooltip and tooltip ~= ItemRefTooltip then return end
    local lines = {}
    if ns.QolEnabled("tooltipItemLevel") then
        local ok, _, _, _, level = ns.Call(ns.Api(C_Item, "GetItemInfo", GetItemInfo), itemId)
        level = ok and ns.Integer(level, 1)
        if level then lines[#lines + 1] = string.format(L.tooltipBaseItemLevel, level) end
    end
    if allowed("stock") or allowed("crafters") then
        local item = ns.Inventory()[itemId]
        if item then
            if allowed("stock") then appendStock(lines, item) end
            if allowed("crafters") then appendCrafters(lines, item) end
        end
    end
    if allowed("stock") and not ns.TooltipDeferral("alsoOn") then appendAlsoOn(lines, itemId) end
    appendAdvice(lines, ns.Advice(), itemId)
    appendCacheNeeds(lines, itemId)
    if allowed("targets") then appendTargets(lines, itemId) end
    if allowed("itemNeeds") then appendItemNeeds(lines, itemId) end
    appendLastTrade(lines, itemId)
    if #lines > 0 then
        ns.Call(tooltip.AddLine, tooltip, "Forever Atlas", 0.89, 0.72, 0.43)
        for _, line in ipairs(lines) do ns.Call(tooltip.AddLine, tooltip, line, 0.84, 0.89, 0.94, true) end
    end
    appendTooltipPrice(tooltip, itemId)
end

local function hookLegacy(tooltip)
    if not tooltip or legacy[tooltip] then return end
    local function onItem(frame)
        if ns.InCombat() then return end
        local ok, _, link = ns.Call(frame.GetItem, frame)
        if ok then annotate(frame, ns.LinkID(link, "item")) end
    end
    legacy[tooltip] = ns.Call(tooltip.HookScript, tooltip, "OnTooltipSetItem", onItem) or nil
end

function ns.CheckTooltip()
    if hooked then return end
    local enums = ns.Value(Enum, "table")
    local types = enums and ns.Value(enums.TooltipDataType, "table")
    local itemType = types and ns.Integer(types.Item, 0)
    if itemType and not next(legacy) then
        hooked = ns.Call(ns.Api(TooltipDataProcessor, "AddTooltipPostCall"), itemType, function(tooltip, data)
            data = ns.Value(data, "table")
            if data then annotate(tooltip, ns.Integer(data.id, 1)) end
        end)
    end
    if not hooked then
        hookLegacy(GameTooltip)
        hookLegacy(ItemRefTooltip)
    end
end

function ns.TooltipAvailable() return hooked or next(legacy) ~= nil end
