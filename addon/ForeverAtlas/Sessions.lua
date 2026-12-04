local _, ns = ...
local bagBaseline, purseBaseline
local historyLimit, lootLimit = 30, 64

function ns.ActiveSession()
    local session = ns.db.activeSession
    return session and session.characterKey == ns.characterKey and session or nil
end

function ns.SessionElapsed(session)
    local now = ns.Now()
    return session.elapsedSeconds + (now and session.runningSince and math.max(0, now - session.runningSince) or 0)
end

function ns.ResetSession()
    bagBaseline, purseBaseline = nil, nil
end

function ns.SuspendSession()
    local session = ns.ActiveSession()
    ns.ResetSession()
    if session and session.runningSince then
        if ns.Enabled("bags") then ns.CaptureBags() end
        if ns.Enabled("money") then ns.CaptureMoney() end
        session.elapsedSeconds = ns.SessionElapsed(session)
        session.runningSince = nil
        ns.Journal("session-paused", "sessions")
    end
end

function ns.PauseSession()
    local session = ns.ActiveSession()
    if not session or not session.runningSince then return end
    ns.Flush()
    ns.SuspendSession()
end

local function begin(session, now)
    ns.Flush()
    ns.ResetSession()
    session.runningSince = now
    if ns.Enabled("bags") then ns.CaptureBags() end
    if ns.Enabled("money") then ns.CaptureMoney() end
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
    ns.Flush()
    ns.SuspendSession()
    session.endedAt = now
    local sessions = ns.db.sessions
    while #sessions >= historyLimit do table.remove(sessions, 1) end
    sessions[#sessions + 1] = session
    ns.db.activeSession = nil
    ns.Journal("session-ended", "sessions")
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

local function addLoot(session, itemId, quantity)
    for _, row in ipairs(session.loot) do
        if row.itemId == itemId then
            row.quantity = math.min(2147483647, row.quantity + quantity)
            return
        end
    end
    if #session.loot < lootLimit then
        session.loot[#session.loot + 1] = { itemId = itemId, quantity = quantity }
    else
        session.lootTruncated = true
    end
end

local function observeBags(session, section)
    if not section or section.completeness ~= "complete" then
        bagBaseline = nil
        if not session.lootGap then session.lootGap = true; ns.Touch() end
        return
    end
    local counts = {}
    for _, item in ipairs(section.items) do counts[item.itemId] = (counts[item.itemId] or 0) + item.quantity end
    if bagBaseline then
        session.lootObserved = true
        for itemId, quantity in pairs(counts) do
            local gain = quantity - (bagBaseline[itemId] or 0)
            if gain > 0 then addLoot(session, itemId, gain) end
        end
    end
    bagBaseline = counts
end

function ns.SessionObservation(name, section)
    local session = ns.ActiveSession()
    if not session or not session.runningSince or not ns.Enabled("sessions") then return end
    if name == "bags" then
        observeBags(session, section)
    elseif name == "money" then
        local copper = section and section.copper
        if copper and purseBaseline then
            session.rawCopper = (session.rawCopper or 0) + copper - purseBaseline
        elseif not copper and not session.moneyGap then
            session.moneyGap = true
            ns.Touch()
        end
        purseBaseline = copper
    end
end

ns.On("PLAYER_LOGIN", function()
    -- Do not attribute offline time or changes left by an interrupted client to a session.
    if ns.db.activeSession and ns.db.activeSession.runningSince then
        ns.db.activeSession.runningSince = nil
        ns.Touch()
    end
end)
