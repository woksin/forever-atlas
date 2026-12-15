local _, ns = ...
local timeoutSeconds, settleSeconds, budgetMilliseconds = 120, 0.35, 2
local observers, gates = {}, {}
local queue, pending = {}, {}
local deferred, dropped, run = 0, 0, 0
local inWorld, loading, combat = false, false, false
local elapsedSeconds, settleUntil = 0, 0
local refreshPending = false
local frame = ns.Read(CreateFrame, "table", "Frame")

local function clock()
    return ns.Read(GetTime, "number") or ns.Now() or elapsedSeconds
end

local function combatLocked()
    if combat then return true end
    local ok, locked
    if InCombatLockdown ~= nil then
        ok, locked = ns.Call(InCombatLockdown)
    else
        ok, locked = ns.Call(UnitAffectingCombat, "player")
    end
    -- Classic clients may return 1/nil instead of true/false.
    return not ok or ns.IsSecret(locked) or (locked ~= nil and locked ~= false)
end

local function blocked(now)
    return not inWorld or loading or now < settleUntil or combatLocked()
end

local function remove(index)
    local job = table.remove(queue, index)
    pending[job.observer.name] = nil
    return job.observer
end

local function finish()
    if #queue ~= 0 then return end
    frame:Hide()
    if refreshPending and not blocked(clock()) then
        refreshPending = false
        if ns.RefreshUI then ns.RefreshUI() end
    end
end

local function prune(now, waiting)
    for index = #queue, 1, -1 do
        local job = queue[index]
        if now >= job.expiresAt then
            remove(index)
            dropped = dropped + 1
        elseif waiting and not job.deferred then
            job.deferred = true
            deferred = deferred + 1
        end
    end
end

local function nextScan()
    -- The first identity reading must precede snapshots queued before world entry.
    if not ns.character and pending.identity then
        for index, job in ipairs(queue) do
            if job == pending.identity then return remove(index) end
        end
    end
    return remove(1)
end

local function hasBudget(started)
    local current = started and ns.Read(debugprofilestop, "number")
    return current and current >= started and current - started < budgetMilliseconds
end

local function ready(name)
    return not gates[name] or gates[name]()
end

local function update(_, elapsed)
    elapsedSeconds = elapsedSeconds + elapsed
    local started = ns.Read(debugprofilestop, "number")
    local now = clock()
    local waiting = blocked(now)
    prune(now, waiting)
    while not waiting and #queue > 0 do
        local observer = nextScan()
        if not ready(observer.name) then
            dropped = dropped + 1
        elseif ns.Enabled(observer.category) then
            run = run + 1
            ns.RunObserver(observer.name, observer.capture)
            pcall(ns.FlushObserverErrors)
            refreshPending = true
            -- Captures are atomic; don't start another once one has spent the frame's budget.
            if not hasBudget(started) then break end
        end
        waiting = blocked(clock())
    end
    finish()
end

local function enqueue(observer)
    if not frame or not ns.db or not ns.Enabled(observer.category) then return end
    local name = observer.name
    if pending[name] or not ready(name) then return end
    local job = { observer = observer, expiresAt = clock() + timeoutSeconds }
    pending[name] = job
    queue[#queue + 1] = job
    if #queue == 1 then frame:Show() end
end

function ns.ObserveAs(name, category, capture, ...)
    local observer = { name = name, category = category, capture = capture }
    observers[#observers + 1] = observer
    for _, event in ipairs({ ... }) do
        ns.ObserveEvent(name, event, function() enqueue(observer) end)
    end
end

function ns.Observe(category, capture, ...)
    ns.ObserveAs(category, category, capture, ...)
end

function ns.QueueCategory(category)
    for _, observer in ipairs(observers) do
        if observer.category == category then enqueue(observer) end
    end
end

-- Only queue scans backed by an open UI. Closing invalidates the job immediately,
-- so closing and reopening between frames cannot reuse stale evidence of readiness.
function ns.GateScan(name, ready, ...)
    gates[name] = ready
    local function close()
        local job = pending[name]
        if not job then return end
        for index, queued in ipairs(queue) do
            if queued == job then
                remove(index)
                dropped = dropped + 1
                finish()
                return
            end
        end
    end
    for _, event in ipairs({ ... }) do ns.ObserveEvent(name, event, close) end
end

-- Runs queued scans now for explicit boundaries (export, session changes, logout), which are
-- not combat-sensitive. Without force, nothing runs while combat-locked; jobs stay queued.
function ns.FlushScans(force)
    if #queue == 0 or (not force and combatLocked()) then return end
    while #queue > 0 do
        local observer = nextScan()
        if not ready(observer.name) then
            dropped = dropped + 1
        elseif ns.Enabled(observer.category) then
            run = run + 1
            ns.RunObserver(observer.name, observer.capture)
        end
    end
    pcall(ns.FlushObserverErrors)
    refreshPending = true
    finish()
end

function ns.ClearScanQueue()
    dropped = dropped + #queue
    queue, pending, refreshPending = {}, {}, false
    if frame then frame:Hide() end
end

function ns.ReportScanCounts()
    -- Session-only; not part of the imported addonCost section.
    ns.Report(string.format(ns.L.addonCost.scans, deferred, dropped, run))
end

ns.On("LOADING_SCREEN_ENABLED", function() loading = true end)
ns.On("LOADING_SCREEN_DISABLED", function() loading, settleUntil = false, clock() + settleSeconds end)
ns.On("PLAYER_LEAVING_WORLD", function() inWorld = false end)
ns.On("PLAYER_ENTERING_WORLD", function() inWorld, settleUntil = true, clock() + settleSeconds end)
ns.On("PLAYER_REGEN_DISABLED", function() combat = true end)
ns.On("PLAYER_REGEN_ENABLED", function() combat = false end)

if frame then
    frame:Hide()
    frame:SetScript("OnUpdate", update)
end
