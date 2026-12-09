local _, ns = ...
local L = ns.L
local search, sessionControls, cost, note, detailStatus
local loadedSessionId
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

local function valuation(view, loot)
    if #loot == 0 then return end
    local advice = ns.Advice()
    if not advice then view.Secondary(L.sessionPanel.valueUnavailable); return end
    local total, priced = 0, 0
    for _, entry in ipairs(loot) do
        local value = advice.items[entry.itemId]
        if value and value.marketNetCopper then
            local estimate = total + entry.quantity * value.marketNetCopper
            if math.abs(estimate) > 9007199254740991 then
                view.Secondary(L.sessionPanel.valueOutOfRange)
                return
            end
            total, priced = estimate, priced + 1
        end
    end
    if priced == 0 then view.Secondary(L.sessionPanel.valueNone); return end
    view.Secondary(string.format(L.sessionPanel.value, ns.Copper(total), priced, #loot, advice.scope.market, ns.Age(advice.issuedAt)))
end

local function showSummary(view, session)
    local text = L.sessionPanel
    view.Text(string.format(text.elapsed, ns.Duration(ns.SessionElapsed(session)), ns.Copper(session.rawCopper)))
    view.Secondary(session.lootCapture and text.receiptNote or text.gainsNote)
    if session.manualCostCopper then view.Text(string.format(text.manualCost, ns.Copper(session.manualCostCopper))) end
    if session.note then view.Text(string.format(text.noteRow, session.note)) end
    if session.moneyGap or session.lootGap or session.lootTruncated or (session.lootCapture and session.lootCapture.partial) then view.Secondary(text.gaps) end
    if #session.loot == 0 then
        view.Text(session.lootCapture and text.noReceipts or (session.lootObserved and text.noGains or text.gainsUnknown))
    else
        valuation(view, session.loot)
        for _, row in ipairs(session.loot) do view.Text(string.format(text.lootRow, row.quantity, ns.ItemLabel(row.itemId))) end
    end
end

function ns.Panels.session(view)
    local session = ns.ActiveSession()
    local text = L.sessionPanel
    if session then
        view.Title(session.runningSince and text.running or text.paused)
        if session.runningSince then view.Action(text.pause, perform(ns.PauseSession))
        elseif ns.Enabled("sessions") then view.Action(text.resume, perform(ns.ResumeSession)) end
        view.Action(text.finish, perform(ns.EndSession))
        showSummary(view, session)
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
