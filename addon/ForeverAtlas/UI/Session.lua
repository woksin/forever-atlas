local _, ns = ...
local search, sessionControls, cost, note, detailStatus
local loadedSessionId
local timerArmed, searchPending = false, false

function ns.BuildControls(window, top)
    search = ns.Input(window, 345, "Search items by name or item ID", 64)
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
    local clear = ns.Button(search, 55, 26, "Clear", function() search.input:SetText(""); ns.RefreshUI() end)
    clear:SetPoint("BOTTOMLEFT", search, "BOTTOMRIGHT", 6, 0)
    search:Hide()
    sessionControls = CreateFrame("Frame", nil, window)
    sessionControls:SetSize(570, 74)
    sessionControls:SetPoint("TOPLEFT", 20, top)
    cost = ns.Input(sessionControls, 117, "Manual cost (copper)", 10)
    cost:SetPoint("TOPLEFT")
    note = ns.Input(sessionControls, 351, "Local note (no private information)", 180)
    note:SetPoint("TOPLEFT", 125, 0)
    local save = ns.Button(sessionControls, 69, 26, "Save", function()
        local ok = ns.SetSessionDetails(cost.input:GetText(), note.input:GetText())
        detailStatus:SetText(ok and "Details saved for this session." or "Use a whole nonnegative cost and a plain note, or leave blank.")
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
        if ns.InCombat() then ns.Report("Change the session after combat."); return end
        action()
        ns.RefreshUI()
    end
end

local function valuation(view, loot)
    if #loot == 0 then return end
    local advice = ns.Advice()
    if not advice then view.Secondary("Provisional value unavailable without scoped companion prices."); return end
    local total, priced = 0, 0
    for _, entry in ipairs(loot) do
        local value = advice.items[entry.itemId]
        if value and value.marketNetCopper then
            local estimate = total + entry.quantity * value.marketNetCopper
            if math.abs(estimate) > 9007199254740991 then
                view.Secondary("Provisional value outside display range.")
                return
            end
            total, priced = estimate, priced + 1
        end
    end
    if priced == 0 then view.Secondary("No cached value for these item IDs."); return end
    view.Secondary("Provisional loot value, not realized income: " .. ns.Copper(total) .. " · " .. priced .. "/" .. #loot
        .. " rows priced · " .. advice.scope.market .. " · " .. ns.Age(advice.issuedAt))
end

local function showSummary(view, session)
    view.Text("Elapsed: " .. ns.Duration(ns.SessionElapsed(session)) .. " · Observed raw gold (net purse movement): " .. ns.Copper(session.rawCopper))
    view.Secondary("Bag gains can include trades, withdrawals or moves between storage. Purchases affect purse movement. This is not profit.")
    if session.manualCostCopper then view.Text("Manual cost (not subtracted automatically): " .. ns.Copper(session.manualCostCopper)) end
    if session.note then view.Text("Note: " .. session.note) end
    if session.moneyGap or session.lootGap or session.lootTruncated then view.Secondary("Some observations were unavailable or capped.") end
    if #session.loot == 0 then
        view.Text(session.lootObserved and "No bag gains observed." or "Bag gains unknown: no comparable full snapshots yet.")
    else
        valuation(view, session.loot)
        for _, row in ipairs(session.loot) do view.Text(row.quantity .. " × " .. ns.ItemLabel(row.itemId)) end
    end
end

function ns.Panels.session(view)
    local session = ns.ActiveSession()
    if session then
        view.Title(session.runningSince and "Session running" or "Session paused")
        if session.runningSince then view.Action("Pause", perform(ns.PauseSession))
        elseif ns.Enabled("sessions") then view.Action("Resume", perform(ns.ResumeSession)) end
        view.Action("End and archive", perform(ns.EndSession))
        showSummary(view, session)
    else
        view.Title("Farm journal")
        if ns.db.activeSession then
            view.Text("There is a paused session on " .. ns.CharacterLabel(ns.db.activeSession.characterKey) .. ". Finish it on that character.")
        elseif ns.character and ns.Enabled("sessions") then
            view.Action("Start a session", perform(ns.StartSession))
        else
            view.Text("Enable character identity and session collection in Settings to start.")
        end
        view.Secondary("Only running time is counted. Reloading or logging out pauses the session.")
        local sessions = ns.db.sessions
        if #sessions > 0 then
            local last = sessions[#sessions]
            view.Title("Last finished · " .. ns.CharacterLabel(last.characterKey) .. " · " .. ns.Age(last.endedAt))
            showSummary(view, last)
            if #sessions > 1 then
                view.Title("Earlier sessions retained locally")
                for i = #sessions - 1, 1, -1 do
                    local entry = sessions[i]
                    view.Text(ns.CharacterLabel(entry.characterKey) .. " · " .. ns.Age(entry.endedAt) .. " · "
                        .. ns.Duration(entry.elapsedSeconds) .. " · " .. ns.Copper(entry.rawCopper))
                end
            end
        end
    end
end
