local _, ns = ...
local L = ns.L
local panels = {}
local pages, lastQuery = {}, nil
local openProfession, openProfessionOwner
ns.Panels = panels

local function page(view, key, count, pageSize)
    local maximum = math.max(1, math.ceil(count / pageSize))
    local current = math.min(pages[key] or 1, maximum)
    pages[key] = current
    if maximum > 1 then
        view.Secondary(string.format(L.paging.page, current, maximum))
        if current > 1 then view.Action(L.paging.previous, function() pages[key] = current - 1; ns.RefreshUI(true) end) end
        if current < maximum then view.Action(L.paging.next, function() pages[key] = current + 1; ns.RefreshUI(true) end) end
    end
    return (current - 1) * pageSize + 1, math.min(current * pageSize, count)
end

local function section(character, name)
    return character and character.sections and character.sections[name]
end

local function coverage(character, name)
    local observed = section(character, name)
    if not observed then return L.completeness.unknown end
    return (L.completeness[observed.completeness] or observed.completeness) .. " · " .. ns.Age(observed.observedAt)
end

local function exportState(view, advice)
    local text = L.exportState
    local exported = ns.db.exportGeneration > 0 and ns.Age(ns.db.exportedAt) or text.notPrepared
    view.Secondary(string.format(text.export, exported, ns.db.exportGeneration))
    if not advice or not advice.generatedAt then
        view.Secondary(string.format(text.import, advice and ns.Age(advice.importedAt) or text.unknown))
    end
    view.Secondary(string.format(text.advice, advice and ns.Age(advice.generatedAt or advice.issuedAt) or text.unavailable))
end

local hubCaches = { "agenda", "shopping", "craftQueue", "raidPrep", "sell", "route", "targets", "goals", "mail" }
function panels.hub(view)
    view.Title(L.hub)
    view.Action(L.planHud.title, function() ns.TogglePlanHud() end)
    local exported = ns.db.exportGeneration > 0 and ns.Integer(ns.db.exportedAt, 1, 253402300799)
    if exported then
        view.Secondary(string.format(L.hubExport, ns.db.exportGeneration, ns.AgendaTime(exported), ns.Age(exported)))
    else
        view.Secondary(L.hubNoExport)
    end
    ns.DrawHoldingsSearch(view)
    view.Title(L.hubCaches)
    for _, tab in ipairs(hubCaches) do
        local status, generated, expires = ns.CacheSummary(tab)
        local label = string.format(L.hubCacheState, L[tab], L.hubStates[status])
        if tab == "targets" or tab == "mail" then
            view.Secondary(label)
        else
            view.Action(label, function() ns.Open(tab) end)
        end
        if generated then view.Secondary(string.format(L.hubCacheTimes, ns.Age(generated), ns.AgendaTime(expires))) end
    end
    return true
end

local function recommendations(view, advice)
    local text = L.commandCenter
    view.Title(string.format(text.itemsTitle, advice.scope.market))
    view.Secondary(string.format(text.build, advice.scope.build))
    if #advice.items == 0 then view.Secondary(text.noItems) end
    local first, last = page(view, "recommendations", #advice.items, 12)
    for i = first, last do
        local item = advice.items[i]
        view.Title(string.format(text.item, i, item.title, item.itemId))
        if item.note and item.note ~= "" then view.Text(item.note) end
        if item.reasonCode then view.Secondary(string.format(text.reasonCode, item.reasonCode)) end
        local copper = item.copper ~= nil and string.format(text.copperCached, string.format("%.0f", item.copper)) or L.exportState.unavailable
        view.Secondary(string.format(text.copper, copper))
    end
end

local drawnNow = {}
function panels.now(view)
    drawnNow = ns.NowLines()
    for _, line in ipairs(drawnNow) do view.Text(line.text) end
    return true
end

function ns.NowUnchanged()
    for i, line in ipairs(ns.NowLines()) do
        if not drawnNow[i] or drawnNow[i].mark ~= line.mark then return false end
    end
    return true
end

function panels.more(view)
    for _, page in ipairs(ns.morePages) do
        view.Action(L[page], function() ns.Open(page) end)
    end
end

function panels.today(view)
    local advice, reason = ns.TodayAdvice()
    local text = L.commandCenter
    view.Title(text.title)
    exportState(view, advice)
    if not advice then
        view.Text(string.format(L.noAdviceReason, L.noAdvice, reason))
        view.Secondary(text.withoutCompanion)
        for _, row in ipairs({
            { "bank", text.bank },
            { "mail", text.mail },
            { "professions", text.professions },
            { "lockouts", text.lockouts },
        }) do
            if ns.Enabled(row[1]) and not section(ns.character, row[1]) then view.Text(row[2]) end
        end
        return
    end
    if advice.generatedAt then
        recommendations(view, advice)
        return true -- Keep checking scope and expiry while these rows are visible.
    end
    view.Title(string.format(text.actions, advice.scope.market))
    view.Secondary(string.format(text.source, advice.source, advice.model, advice.scope.gameBuild))
    if #advice.actions == 0 then view.Secondary(text.noActions) end
    for i, action in ipairs(advice.actions) do
        view.Title(i .. ". " .. action.title)
        view.Text(string.format(text.reason, action.reason, action.confidence, action.reasonCode))
        if action.prerequisite then view.Secondary(string.format(text.prerequisite, action.prerequisite)) end
        if action.assumption then view.Secondary(string.format(text.assumes, action.assumption)) end
        if action.alternative then view.Secondary(string.format(text.alternative, action.alternative)) end
    end
end

function panels.agenda(view)
    local agenda = ns.CachedAgenda()
    if not agenda then
        view.Secondary(L.agendaUnavailable)
        return
    end
    view.Title(string.format(L.agendaCachedAt, ns.AgendaTime(agenda.generatedAt)))
    view.Secondary(L.agendaCacheNotice)
    if #agenda.items == 0 then view.Text(L.agendaEmpty) end
    local first, last = page(view, "agenda", #agenda.items, 12)
    for i = first, last do
        local item = agenda.items[i]
        view.Text(item.label)
        view.Secondary(string.format(L.agendaRow, ns.AgendaTime(item.at), L.agendaKinds[item.kind], L.agendaStatuses[item.status], item.source))
    end
    return true
end

local function goalValue(measure, value, isShortfall)
    if value == nil then return L.goalUnknown end
    if measure == "Gold" then return string.format(L.goalCopper, value) end
    if measure == "Reputation" and not isShortfall then return L.goalStandings[value] or L.goalUnknown end
    return string.format("%.0f", value)
end

local function goalProgress(view, goal)
    if goal.observed ~= nil or goal.required ~= nil then
        local progress = string.format(L.goalProgress, goalValue(goal.measure, goal.observed), goalValue(goal.measure, goal.required))
        if goal.isLowerBound then progress = progress .. L.goalLowerBound end
        view.Secondary(progress)
    end
    if goal.shortfall ~= nil then view.Secondary(string.format(L.goalShortfall, goalValue(goal.measure, goal.shortfall, true))) end
    if goal.hasMissingObservations then view.Secondary(L.goalMissingObservations) end
end

local function showGoal(view, goal)
    local details = L.goalMeasures[goal.measure] .. " · " .. L.goalStates[goal.state]
    if goal.subject then details = details .. " · " .. goal.subject end
    view.Title(goal.name)
    view.Secondary(details)
    goalProgress(view, goal)
    if goal.deadline then view.Secondary(string.format(L.goalDeadline, ns.AgendaTime(goal.deadline))) end
    local owners = {}
    for i, owner in ipairs(goal.owners) do owners[i] = owner.name or L.goalUnknownOwner end
    view.Secondary(#owners == 0 and L.goalWorkspaceWide or string.format(L.goalOwners, table.concat(owners, ", ")))
    for _, hint in ipairs(goal.hints) do view.Text(string.format(L.goalHint, hint)) end
end

function panels.goals(view)
    local cache = ns.CachedGoals()
    if not cache then
        view.Secondary(L.goalsUnavailable)
        return
    end
    view.Title(string.format(L.goalsCachedAt, ns.AgendaTime(cache.generatedAt)))
    view.Secondary(L.goalsCacheNotice)
    local goals = {}
    for _, goal in ipairs(cache.goals) do
        if ns.GoalApplies(goal.owners, cache.characterId) then goals[#goals + 1] = goal end
    end
    if #goals == 0 then view.Text(L.goalsEmpty) end
    local first, last = page(view, "goals", #goals, 6)
    for i = first, last do showGoal(view, goals[i]) end
    return true
end

local auctionHouseOpen = false
local function refreshShopping()
    if ns.Showing("shopping") then ns.RefreshUI() end
end
ns.On("AUCTION_HOUSE_SHOW", function() auctionHouseOpen = true; refreshShopping() end)
ns.On("AUCTION_HOUSE_CLOSED", function() auctionHouseOpen = false; refreshShopping() end)
ns.On("PLAYER_ENTERING_WORLD", function() auctionHouseOpen = false; refreshShopping() end)
ns.On("BAG_UPDATE_DELAYED", refreshShopping)

local shoppingShown, checklistExpiresAt
local function checklistPrice(price, text)
    if not price then return text.priceInApp end
    if price.totalCopper % price.units == 0 then return string.format(text.price, price.totalCopper / price.units) end
    return string.format(text.priceLot, price.totalCopper, price.units)
end

local function drawOpportunityChecklist(view)
    local rows, expiresAt = ns.CachedOpportunityChecklist()
    checklistExpiresAt = expiresAt
    if not expiresAt then return end
    local text = L.opportunityChecklist
    view.Title(text.title)
    view.Secondary(text.notice)
    for _, row in ipairs(rows) do
        view.Text(string.format(text.item, ns.ItemLabel(row.itemId), row.itemId, row.units))
        view.Secondary(checklistPrice(row.maxUnitPrice, text))
        view.Secondary(string.format(text.evidence, text.bands[row.evidenceAgeBand], ns.AgendaTime(row.expiresAt)))
    end
end

function ns.ShoppingCachesCurrent()
    if shoppingShown and not ns.CachedShopping() then return false end
    local now = checklistExpiresAt and ns.Now()
    return not checklistExpiresAt or (now and now < checklistExpiresAt)
end

-- Local bag estimates only. Scan each pending output ID once per refresh, never bank or tradeskill state.
local craftQueue, craftProgress, craftBags
local function observeCraftQueue(data)
    if craftQueue ~= data then
        craftQueue, craftProgress, craftBags = data, {}, {}
    end
    local sampled = {}
    for index, step in ipairs(data.items) do
        local id = step.itemId
        if id and not sampled[id] and not craftProgress[index] then
            sampled[id] = true
            local count = ns.LiveBagCount(id)
            local prior = craftBags[id]
            if count == nil then
                craftBags[id] = nil
            else
                local gain = prior and math.max(0, prior.gain + count - prior.count) or 0
                if gain >= step.units then
                    craftProgress[index] = true
                    -- Don't spend the same gain again if a later batch has this output too.
                    gain = 0
                end
                craftBags[id] = { count = count, gain = gain }
            end
        end
    end
end

function panels.craftQueue(view)
    local text = L.craftQueueText
    local data = ns.CachedCraftQueue()
    if not data then
        craftQueue, craftProgress, craftBags = nil, nil, nil
        view.Secondary(text.unavailable)
        return
    end
    observeCraftQueue(data)
    view.Title(string.format(text.cachedAt, ns.AgendaTime(data.generatedAt)))
    if #data.items == 0 then view.Text(text.empty); return true end
    view.Secondary(text.notice)
    local first, last = page(view, "craftQueue", #data.items, 12)
    for index = first, last do
        local step = data.items[index]
        local name = step.name ~= "" and step.name or string.format(text.recipe, step.recipeId)
        view.Text(string.format(text.row, index, step.intermediate and text.intermediate or text.final, step.crafts, name))
        local status = craftProgress[index] and text.checked or not step.itemId and text.unknownOutput
            or (craftBags[step.itemId] and text.pending or text.noCount)
        view.Secondary(status)
    end
    return true
end

ns.On("BAG_UPDATE_DELAYED", function()
    if ns.InCombat() then return end
    if ns.Showing("craftQueue") then
        ns.RefreshUI()
    elseif craftQueue then
        local current = ns.CachedCraftQueue()
        if current == craftQueue then observeCraftQueue(current)
        else craftQueue, craftProgress, craftBags = nil, nil, nil end
    end
end)

function panels.shopping(view)
    drawOpportunityChecklist(view)
    local shopping = ns.CachedShopping()
    shoppingShown = shopping ~= nil
    if not shopping then
        view.Secondary(L.shoppingUnavailable)
        return checklistExpiresAt ~= nil
    end
    view.Title(string.format(L.shoppingCachedAt, ns.AgendaTime(shopping.generatedAt)))
    view.Secondary(L.shoppingCacheNotice)
    if auctionHouseOpen then view.Title(L.shoppingAuctionHouse) end
    if #shopping.items == 0 then view.Text(L.shoppingEmpty) end
    local first, last = page(view, "shopping", #shopping.items, 12)
    for i = first, last do
        local item = shopping.items[i]
        local remaining, live = ns.ShoppingRemaining(item)
        view.Text(string.format(L.shoppingRow, item.name, item.itemId))
        view.Secondary(string.format(L.shoppingRemaining, remaining, item.quantity, item.observedQuantity))
        if remaining == 0 then view.Secondary(L.shoppingComplete) end
        if not live then view.Secondary(L.shoppingSnapshotOnly) end
        if item.maxUnitPriceCopper then view.Secondary(string.format(L.shoppingMaxPrice, item.maxUnitPriceCopper)) end
    end
    return true
end

local function refreshRaidPrep()
    if ns.Showing("raidPrep") then ns.RefreshUI() end
end

ns.On("BAG_UPDATE_DELAYED", refreshRaidPrep)
ns.On("PLAYERBANKSLOTS_CHANGED", refreshRaidPrep)
ns.On("PLAYERBANKBAGSLOTS_CHANGED", refreshRaidPrep)
ns.On("BANKFRAME_OPENED", refreshRaidPrep)
ns.On("BANKFRAME_CLOSED", refreshRaidPrep)

local function showPrepItem(view, item)
    view.Text(string.format(L.raidPrepItem, item.name, item.itemId))
    local remaining, bank = ns.RaidPrepRemaining(item)
    if remaining ~= nil then
        local message = string.format(L.raidPrepRemaining, remaining, item.requiredQuantity, bank and L.raidPrepBank or L.raidPrepBags)
        if remaining == 0 then view.Satisfied(message) else view.Secondary(message) end
    else
        view.Secondary(string.format(L.raidPrepNotLive, item.requiredQuantity))
    end
    local observed = item.observedQuantity and string.format("%.0f", item.observedQuantity) or L.unknown
    view.Secondary(string.format(L.raidPrepObserved, observed))
end

local function showPrepAssignment(view, assignment)
    view.Title(assignment.templateName)
    if assignment.raid then
        local label = assignment.raid.cancelled and L.raidPrepCancelled or L.raidPrepRaid
        view.Secondary(string.format(label, assignment.raid.name, ns.AgendaTime(assignment.raid.plannedAt)))
    end
    for _, item in ipairs(assignment.items) do showPrepItem(view, item) end
    if #assignment.manualChecks == 0 then return end
    view.Title(L.raidPrepManual)
    for _, check in ipairs(assignment.manualChecks) do
        view.Text(string.format(check.isChecked and L.raidPrepChecked or L.raidPrepUnchecked, check.text))
    end
end

function panels.raidPrep(view)
    local prep = ns.CachedRaidPrep()
    if not prep then
        view.Secondary(L.raidPrepUnavailable)
        return
    end
    view.Title(string.format(L.raidPrepCachedAt, ns.AgendaTime(prep.generatedAt)))
    view.Secondary(L.raidPrepCacheNotice)
    if #prep.items == 0 then view.Text(L.raidPrepEmpty) end
    local first, last = page(view, "raidPrep", #prep.items, 1)
    for i = first, last do showPrepAssignment(view, prep.items[i]) end
    return true
end

function panels.characters(view)
    local keys = ns.SortedCharacters()
    if #keys == 0 then view.Text(L.noCharacter); return end
    local text = L.charactersPanel
    view.Secondary(text.notice)
    local first, last = page(view, "characters", #keys, 20)
    for i = first, last do
        local key = keys[i]
        local character = ns.db.characters[key]
        local money = section(character, "money")
        view.Title(string.format(text.title, ns.CharacterLabel(key),
            character.level and string.format(text.level, character.level) or text.levelUnknown))
        view.Text(string.format(text.summary, character.class or text.classUnknown, character.faction or text.factionUnknown,
            ns.Copper(money and money.copper), ns.Age(money and money.observedAt)))
        view.Secondary(string.format(text.seen, ns.Age(character.observedAt), coverage(character, "bags"),
            coverage(character, "bank"), coverage(character, "mail")))
    end
end

local function inventoryMatch(itemId, query, numeric)
    if query == "" then return true end
    if numeric then return itemId == numeric end
    local name = ns.ItemName(itemId)
    return name and name:lower():find(query, 1, true) ~= nil
end

function panels.inventory(view)
    local index, ids = ns.Inventory(), {}
    local query = ns.InventoryQuery()
    if query ~= lastQuery then
        pages.inventory, lastQuery = 1, query
    end
    local numeric = tonumber(query:match("^#?(%d+)$") or "")
    for itemId, item in pairs(index) do
        if next(item.owners) and inventoryMatch(itemId, query, numeric) then ids[#ids + 1] = itemId end
    end
    table.sort(ids)
    local text = L.inventoryPanel
    view.Secondary(text.notice)
    if #ids == 0 then view.Text(text.none); return end
    local first, last = page(view, "inventory", #ids, 14)
    for i = first, last do
        local id = ids[i]
        local owners = index[id].owners
        local total = 0
        for _, owner in pairs(owners) do total = total + owner.quantity end
        view.Title(string.format(text.item, ns.ItemLabel(id), id, total))
        local characterKeys = ns.SortedCharacters(owners)
        for j = 1, math.min(#characterKeys, 8) do
            local key = characterKeys[j]
            local owner = owners[key]
            local positions, seen = {}, {}
            for k = 1, math.min(#owner.locations, 5) do
                local location = owner.locations[k]
                positions[#positions + 1] = string.format(text.position, location.label, location.quantity)
                local group = location.label:match("^([^:]+)")
                if group then seen[group] = location.at end
            end
            local suffix = #owner.locations > 5 and " …" or ""
            local dates = {}
            for _, group in ipairs({ "bag", "bank", "mail", "equipped" }) do
                if seen[group] then dates[#dates + 1] = string.format(text.dated, text.groups[group], ns.Age(seen[group])) end
            end
            view.Text(string.format(text.ownerRow, ns.CharacterLabel(key), ns.ShortLocations(owner), table.concat(positions, ", "), suffix))
            if #dates > 0 then view.Secondary(table.concat(dates, " · ")) end
        end
        if #characterKeys > 8 then view.Secondary(text.more) end
    end
end

function panels.professions(view)
    local any, keys = false, {}
    local text = L.professionsPanel
    view.Secondary(text.notice)
    for _, key in ipairs(ns.SortedCharacters()) do
        local observed = section(ns.db.characters[key], "professions")
        if observed and observed.skills and #observed.skills > 0 then keys[#keys + 1] = key end
    end
    local first, last = page(view, "professions", #keys, 5)
    for i = first, last do
        local key = keys[i]
        local character = ns.db.characters[key]
        local professions = section(character, "professions")
        if professions and professions.skills and #professions.skills > 0 then
            any = true
            local booksByKey = {}
            local recipeSection = section(character, "recipes")
            for _, book in ipairs(recipeSection and recipeSection.books or {}) do booksByKey[book.professionKey] = book end
            view.Title(ns.CharacterLabel(key))
            for _, skill in ipairs(professions.skills) do
                local book = booksByKey[skill.professionKey]
                local label = book and book.name or skill.professionKey
                local summary = label .. " · " .. skill.skill .. (skill.maxSkill and "/" .. skill.maxSkill or "")
                if book then
                    local expanded = openProfessionOwner == key and openProfession == skill.professionKey
                    view.Action(string.format(expanded and text.expanded or text.collapsed, summary, #book.recipes, ns.Age(book.observedAt)), function()
                        openProfessionOwner, openProfession = key, not expanded and skill.professionKey or nil
                        pages.recipes = 1
                        ns.RefreshUI()
                    end)
                    if expanded then
                        local firstRecipe, lastRecipe = page(view, "recipes", #book.recipes, 25)
                        for j = firstRecipe, lastRecipe do
                            local recipe = book.recipes[j]
                            local name = recipe.outputItemId and ns.ItemLabel(recipe.outputItemId) or text.noOutput
                            view.Text(string.format(text.recipe, recipe.recipeId, name))
                        end
                    end
                else
                    view.Text(string.format(text.listUnknown, summary))
                end
            end
        end
    end
    if not any then view.Text(text.none) end
end

local function timerState(timestamp, observed, unlocked)
    local now = ns.Now()
    local text = L.timersPanel
    if unlocked then return text.notLocked end
    if not timestamp or not now or not observed then return text.readyUnknown end
    if timestamp <= observed then return text.readyAtObservation end
    if timestamp <= now then return text.inferredReady end
    return string.format(text.due, ns.Duration(timestamp - now))
end

function panels.timers(view)
    local any, rows = false, 0
    local text = L.timersPanel
    view.Secondary(text.notice)
    view.Action(text.refresh, ns.RefreshUI)
    for _, key in ipairs(ns.SortedCharacters()) do
        local character = ns.db.characters[key]
        local lockouts, recipes = section(character, "lockouts"), section(character, "recipes")
        if lockouts or recipes then
            any = true
            view.Title(ns.CharacterLabel(key))
            view.Secondary(string.format(text.coverage, coverage(character, "lockouts"), coverage(character, "recipes")))
            for _, instance in ipairs(lockouts and lockouts.instances or {}) do
                view.Text(string.format(text.row, instance.name .. (instance.difficulty and " (" .. instance.difficulty .. ")" or ""),
                    timerState(instance.resetsAt, lockouts.observedAt, instance.locked == false)))
                rows = rows + 1
                if rows >= 160 then view.Secondary("More timers are stored in the local export."); return end
            end
            if lockouts and #lockouts.instances == 0 then view.Secondary(text.noLockouts) end
            local known = 0
            for _, book in ipairs(recipes and recipes.books or {}) do
                for _, recipe in ipairs(book.recipes) do
                    if recipe.readyAt then
                        local name = recipe.name or (recipe.outputItemId and ns.ItemLabel(recipe.outputItemId))
                            or (recipe.recipeId and string.format(L.professionsPanel.recipeNumber, recipe.recipeId)) or L.professionsPanel.unknownRecipe
                        view.Text(string.format(text.recipeRow, name, timerState(recipe.readyAt, book.observedAt), ns.Age(book.observedAt)))
                        rows, known = rows + 1, known + 1
                        if rows >= 160 then view.Secondary("More timers are stored in the local export."); return end
                    end
                end
            end
            if recipes and known == 0 then view.Secondary(text.noCooldowns) end
        end
    end
    if not any then view.Text(text.none) end
end

function panels.guide(view)
    local advice, status = ns.Advice()
    local text = L.guidePanel
    view.Title(L.guide)
    if not advice then view.Text(string.format(L.noAdviceReason, L.noAdvice, status)); return end
    view.Secondary(string.format(text.scope, ns.CharacterLabel(ns.characterKey), advice.scope.market, ns.Age(advice.issuedAt)))
    view.Secondary(text.notice)
    if #advice.steps == 0 then view.Text(text.empty) end
    for i, step in ipairs(advice.steps) do
        local done = ns.GuideDone(advice.planId, step.id)
        local detail = step.itemId and string.format(text.detail, step.quantity, ns.ItemLabel(step.itemId)) or ""
        view.Action(string.format(done and text.done or text.pending, i, step.title, detail), function()
            ns.ToggleGuideStep(step.id)
            ns.RefreshUI()
        end)
        if step.prerequisite then view.Secondary(string.format(L.commandCenter.prerequisite, step.prerequisite)) end
    end
end

ns.On("ADDON_LOADED", function() if ns.Showing("settings") then ns.RefreshUI() end end)
