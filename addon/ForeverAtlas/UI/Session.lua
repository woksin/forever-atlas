local _, ns = ...
local L = ns.L
local search, sessionControls, cost, note, detailStatus
local loadedSessionId
local routeSession, routeName, choosingRoute, possibleBest
local maxSafeInteger = 9007199254740991
local timerArmed, searchPending = false, false

function ns.BuildControls(window, top)
    search = ns.Input(window, 345, L.sessionPanel.search, 64)
    search:SetPoint("TOPLEFT", 20, top)
    search.input:SetScript("OnEnterPressed", function(self) self:ClearFocus(); ns.RefreshUI() end)
    search.input:SetScript("OnTextChanged", function(_, user)
        if not user or searchPending then return end
        searchPending = ns.Call(ns.Api(C_Timer, "After"), 0.2, function()
            searchPending = false
            if ns.Showing("inventory") then ns.RefreshUI() end
        end)
        if not searchPending then ns.RefreshUI() end
    end)
    local clear = ns.Button(search, 55, 26, L.sessionPanel.clear, function() search.input:SetText(""); ns.RefreshUI() end)
    clear:SetPoint("BOTTOMLEFT", search, "BOTTOMRIGHT", 6, 0)
    search:Hide()
    sessionControls = CreateFrame("Frame", nil, window)
    sessionControls:SetSize(570, 74)
    sessionControls:SetPoint("TOPLEFT", 20, top)
    cost = ns.Input(sessionControls, 117, L.sessionPanel.cost, 10)
    cost:SetPoint("TOPLEFT")
    note = ns.Input(sessionControls, 351, L.sessionPanel.note, 180)
    note:SetPoint("TOPLEFT", 125, 0)
    local save = ns.Button(sessionControls, 69, 26, L.sessionPanel.save, function()
        local ok = ns.SetSessionDetails(cost.input:GetText(), note.input:GetText())
        detailStatus:SetText(ok and L.sessionPanel.saved or L.sessionPanel.invalid)
    end)
    save:SetPoint("TOPLEFT", 486, -20)
    detailStatus = sessionControls:CreateFontString(nil, "ARTWORK", "GameFontHighlightSmall")
    detailStatus:SetPoint("TOPLEFT", 2, -52)
    sessionControls:Hide()
end

function ns.InventoryQuery()
    return search.input:GetText():lower():match("^%s*(.-)%s*$")
end

local function tick()
    timerArmed = false
    if ns.Showing("session") and not ns.InCombat() then ns.RefreshUI() end
end

function ns.ShowControls(tab)
    search:SetShown(tab == "inventory")
    local session = tab == "session" and ns.ActiveSession()
    sessionControls:SetShown(session and ns.Enabled("sessions") or false)
    if session and ns.Enabled("sessions") then
        if loadedSessionId ~= session.id then
            loadedSessionId = session.id
            cost.input:SetText(session.manualCostCopper and tostring(session.manualCostCopper) or "")
            note.input:SetText(session.note or "")
            detailStatus:SetText("")
        end
        if session.runningSince and not timerArmed then timerArmed = ns.Call(ns.Api(C_Timer, "After"), 1, tick) end
        return 74
    end
    return tab == "inventory" and 50 or 0
end

local function perform(action)
    return function()
        if ns.InCombat() then ns.Report(L.sessionPanel.afterCombat); return end
        action()
        ns.RefreshUI()
    end
end

local function valuation(loot)
    if #loot == 0 then return end
    local advice = ns.Advice()
    if not advice then return nil, L.sessionPanel.valueUnavailable end
    local total, priced = 0, 0
    for _, entry in ipairs(loot) do
        local value = advice.items[entry.itemId]
        if value and value.marketNetCopper then
            local estimate = total + entry.quantity * value.marketNetCopper
            if math.abs(estimate) > maxSafeInteger then return nil, L.sessionPanel.valueOutOfRange end
            total, priced = estimate, priced + 1
        end
    end
    if priced == 0 then return nil, L.sessionPanel.valueNone end
    return priced == #loot and total or nil,
        string.format(L.sessionPanel.value, ns.Copper(total), priced, #loot, advice.scope.market, ns.Age(advice.issuedAt))
end

local function pace(session, total)
    if total == nil then return end
    local elapsed = ns.SessionElapsed(session)
    if elapsed <= 0 then return end
    local rate = total / elapsed * 3600
    if math.abs(rate) <= maxSafeInteger then return math.floor(rate) end
end

local function selectRoute(name)
    return function()
        routeName, choosingRoute = name, false
        ns.RefreshUI(true)
    end
end

local function matchedRoute(routes)
    local key = routeName and routeName:lower()
    for _, row in ipairs(routes or {}) do
        if row.name:lower() == key then return row end
    end
end

local function routePicker(view, routes, row)
    if not routes or #routes == 0 then return end
    local text = L.sessionPanel
    view.Action(string.format(text.ghostRoute, row and row.name or text.ghostNone), function()
        choosingRoute = not choosingRoute
        ns.RefreshUI()
    end)
    if not choosingRoute then return end
    view.Action(text.ghostNone, selectRoute(nil))
    for _, route in ipairs(routes) do view.Action(route.name, selectRoute(route.name)) end
end

local function difference(rate, reference)
    local text = L.sessionPanel
    if rate == reference then return text.ghostEven end
    return string.format(rate > reference and text.ghostAhead or text.ghostBehind, ns.Copper(math.abs(rate - reference)))
end

local function showGhost(view, session, total, row)
    local rate = row and pace(session, total)
    if not rate then return end
    local text = L.sessionPanel
    local best, usual = row.bestCopperPerHour, row.medianCopperPerHour
    local floor, ceiling = math.min(0, rate, usual), math.max(1, rate, best)
    view.Progress(string.format(text.ghostEstimate, ns.Copper(rate)), (rate - floor) / (ceiling - floor))
    view.Secondary(string.format(text.ghostUsual, ns.Copper(usual), difference(rate, usual)))
    view.Secondary(string.format(text.ghostBest, ns.Copper(best), difference(rate, best)))
end

local function finish(session)
    local row = matchedRoute(ns.FarmPaceRoutes())
    ns.EndSession()
    if not session.endedAt then return end
    local rate = row and pace(session, valuation(session.loot))
    possibleBest = rate and rate > row.bestCopperPerHour and session or nil
    routeSession, routeName, choosingRoute = nil, nil, false
end

local function showSummary(view, session, route)
    local text = L.sessionPanel
    view.Text(string.format(text.elapsed, ns.Duration(ns.SessionElapsed(session)), ns.Copper(session.rawCopper)))
    view.Secondary(session.lootCapture and text.receiptNote or text.gainsNote)
    if session.manualCostCopper then view.Text(string.format(text.manualCost, ns.Copper(session.manualCostCopper))) end
    if session.note then view.Text(string.format(text.noteRow, session.note)) end
    if session.moneyGap or session.lootGap or session.lootTruncated or (session.lootCapture and session.lootCapture.partial) then view.Secondary(text.gaps) end
    if #session.loot == 0 then
        view.Text(session.lootCapture and text.noReceipts or (session.lootObserved and text.noGains or text.gainsUnknown))
    else
        local total, message = valuation(session.loot)
        view.Secondary(message)
        showGhost(view, session, total, route)
        for _, row in ipairs(session.loot) do view.Text(string.format(text.lootRow, row.quantity, ns.ItemLabel(row.itemId))) end
    end
end

function ns.Panels.session(view)
    local session = ns.ActiveSession()
    local text = L.sessionPanel
    if session then
        if routeSession ~= session then
            routeSession, routeName, choosingRoute = session, nil, false
        end
        local routes = ns.FarmPaceRoutes()
        local route = matchedRoute(routes)
        view.Title(session.runningSince and text.running or text.paused)
        if session.runningSince then view.Action(text.pause, perform(ns.PauseSession))
        elseif ns.Enabled("sessions") then view.Action(text.resume, perform(ns.ResumeSession)) end
        view.Action(text.finish, perform(function() finish(session) end))
        routePicker(view, routes, route)
        showSummary(view, session, session.runningSince and route)
        return route ~= nil and session.runningSince ~= nil
    else
        view.Title(text.journal)
        if ns.db.activeSession then
            view.Text(string.format(text.pausedElsewhere, ns.CharacterLabel(ns.db.activeSession.characterKey)))
        elseif ns.character and ns.Enabled("sessions") then
            view.Action(text.start, perform(ns.StartSession))
        else
            view.Text(text.enable)
        end
        view.Secondary(text.counted)
        local sessions = ns.db.sessions
        if #sessions > 0 then
            local last = sessions[#sessions]
            view.Title(string.format(text.last, ns.CharacterLabel(last.characterKey), ns.Age(last.endedAt)))
            if possibleBest == last then view.Secondary(text.ghostPossibleBest) end
            showSummary(view, last)
            if #sessions > 1 then
                view.Title(text.earlier)
                for i = #sessions - 1, 1, -1 do
                    local entry = sessions[i]
                    view.Text(string.format(text.earlierRow, ns.CharacterLabel(entry.characterKey), ns.Age(entry.endedAt),
                        ns.Duration(entry.elapsedSeconds), ns.Copper(entry.rawCopper)))
                end
            end
        end
    end
end
