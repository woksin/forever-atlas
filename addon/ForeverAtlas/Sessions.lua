local _, ns = ...
local purseBaseline
local historyLimit, lootLimit, coinDetailLimit = 30, 64, 32

function ns.ActiveSession()
    local session = ns.db.activeSession
    return session and session.characterKey == ns.characterKey and session or nil
end

function ns.SessionElapsed(session)
    local now = ns.Now()
    return session.elapsedSeconds + (now and session.runningSince and math.max(0, now - session.runningSince) or 0)
end

function ns.ResetSession()
    ns.ResetSessionLoot()
    purseBaseline = nil
end

local function captureSessionHoldings(resetLoot)
    if ns.Enabled("bags") then ns.RunObserver("bags", ns.CaptureBags) end
    -- Pausing ends loot attribution after the final bag reading and before the closing purse reading (ADR 0225).
    if resetLoot then ns.ResetSessionLoot() end
    local ok, copper
    if ns.Enabled("money") then ok, copper = ns.RunObserver("money", ns.CaptureMoney) end
    ns.SessionMoney(ok and copper or nil)
end

function ns.SuspendSession()
    local session = ns.ActiveSession()
    if session and session.runningSince then
        captureSessionHoldings(true)
        session.elapsedSeconds = ns.SessionElapsed(session)
        session.runningSince = nil
        ns.Journal("session-paused", "sessions")
    end
    ns.ResetSession()
end

function ns.PauseSession()
    local session = ns.ActiveSession()
    if not session or not session.runningSince then return end
    ns.FlushScans(false)
    ns.SuspendSession()
end

local function begin(session, now)
    ns.FlushScans(false)
    ns.ResetSession()
    session.lootCapture = session.lootCapture or { partial = session.elapsedSeconds > 0 or #session.loot > 0, unverified = true }
    session.runningSince = now
    captureSessionHoldings()
    ns.Journal("session-running", "sessions")
end

function ns.StartSession()
    local now = ns.Now()
    if not now or not ns.characterKey or not ns.Enabled("sessions") or ns.db.activeSession then return end
    local session = { id = ns.RandomToken("session", now), characterKey = ns.characterKey, startedAt = now,
        elapsedSeconds = 0, loot = {} }
    ns.db.activeSession = session
    begin(session, now)
end

function ns.ResumeSession()
    local session, now = ns.ActiveSession(), ns.Now()
    if session and not session.runningSince and now and ns.Enabled("sessions") then begin(session, now) end
end

function ns.EndSession()
    local session, now = ns.ActiveSession(), ns.Now()
    if not session or not now then return end
    ns.FlushScans(false)
    ns.SuspendSession()
    session.endedAt = now
    local sessions = ns.db.sessions
    while #sessions >= historyLimit do table.remove(sessions, 1) end
    sessions[#sessions + 1] = session
    ns.db.activeSession = nil
    ns.Journal("session-ended", "sessions")
    if ns.OnFarmSessionEnded then ns.OnFarmSessionEnded(now) end
end

function ns.SetSessionDetails(costText, noteText)
    local session = ns.ActiveSession()
    if not session or not ns.Enabled("sessions") then return false end
    local cost = costText ~= "" and ns.Integer(tonumber(costText), 0)
    local note = noteText ~= "" and ns.Plain(noteText, 180)
    if (costText ~= "" and not cost) or (noteText ~= "" and not note) then return false end
    session.manualCostCopper, session.note = cost or nil, note or nil
    ns.Touch()
    return true
end

function ns.SessionAddReceipt(session, itemId, quantity, sourceKind)
    for _, row in ipairs(session.loot) do
        if row.itemId == itemId and row.sourceKind == sourceKind then
            local total = row.quantity + quantity
            row.quantity = math.min(1000000, total)
            if total > row.quantity then session.lootCapture.partial = true end
            ns.Touch()
            return
        end
    end
    if #session.loot < lootLimit then
        session.loot[#session.loot + 1] = { itemId = itemId, quantity = math.min(1000000, quantity), sourceKind = sourceKind }
        if quantity > 1000000 then session.lootCapture.partial = true end
    else
        session.lootTruncated, session.lootCapture.partial = true, true
    end
    ns.Touch()
end

function ns.SessionMoney(copper, cause, matchLoot)
    local session = ns.ActiveSession()
    if not session or not session.runningSince or not ns.Enabled("sessions") then return end
    if copper and purseBaseline then
        local movements = session.coinMovements
        local first = movements == nil
        if first then
            movements = { version = 1, partial = session.rawCopper ~= nil, rows = {} }
            session.coinMovements = movements
        end
        local delta = copper - purseBaseline
        local raw = (session.rawCopper or 0) + delta
        if math.abs(raw) <= 9007199254740991 then
            session.rawCopper = raw
        else
            movements.partial = true
        end
        if delta ~= 0 then
            local lootKind = matchLoot and not cause and delta > 0 and ns.ConfirmSessionLootCoin(delta)
            local kind = (lootKind and "loot") or cause or "other"
            local recent = movements.recent or {}
            if #recent >= coinDetailLimit then table.remove(recent, 1) end
            recent[#recent + 1] = { kind = kind, deltaCopper = delta }
            movements.recent = recent
            local row
            for _, candidate in ipairs(movements.rows) do
                if candidate.kind == kind then row = candidate; break end
            end
            if not row then
                row = { kind = kind, inCopper = 0, outCopper = 0 }
                movements.rows[#movements.rows + 1] = row
            end
            local direction, amount = delta > 0 and "inCopper" or "outCopper", math.abs(delta)
            if amount <= 9007199254740991 - row[direction] then
                row[direction] = row[direction] + amount
                if lootKind then
                    row.lootSources = row.lootSources or {}
                    local source
                    for _, entry in ipairs(row.lootSources) do if entry.sourceKind == lootKind then source = entry; break end end
                    if source then source.inCopper = source.inCopper + amount
                    else row.lootSources[#row.lootSources + 1] = { sourceKind = lootKind, inCopper = amount } end
                end
            else
                movements.partial = true
            end
        end
        if first or delta ~= 0 then ns.Touch() end
    elseif not copper and not session.moneyGap then
        session.moneyGap = true
        ns.Touch()
    end
    purseBaseline = copper
end

function ns.SessionObservation(name, section)
    if name == "bags" then ns.SessionLootBags(section) end
end

ns.On("PLAYER_LOGIN", function()
    -- Do not attribute offline time or changes left by an interrupted client to a session.
    if ns.db.activeSession and ns.db.activeSession.runningSince then
        ns.db.activeSession.runningSince = nil
        ns.db.activeSession.moneyGap = true
        if ns.db.activeSession.lootCapture then ns.db.activeSession.lootCapture.partial = true end
        ns.Touch()
    end
end)
