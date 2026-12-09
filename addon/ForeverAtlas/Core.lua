local addonName, ns = ...
local handlers, observers, pending = {}, {}, {}
local scheduled = false

function ns.IsSecret(value)
    if type(issecretvalue) == "function" then
        local ok, hidden = pcall(issecretvalue, value)
        return not ok or hidden == true
    end
    return false
end

function ns.Value(value, kind)
    if not ns.IsSecret(value) and type(value) == kind then
        return value
    end
end

function ns.Call(api, ...)
    if ns.Value(api, "function") then
        return pcall(api, ...)
    end
    return false
end

function ns.Read(api, kind, ...)
    local ok, value = ns.Call(api, ...)
    if ok then
        return ns.Value(value, kind)
    end
end

function ns.Api(namespace, method, fallback)
    local api = ns.Value(namespace, "table")
    return (api and ns.Value(api[method], "function")) or ns.Value(fallback, "function")
end

function ns.Integer(value, minimum, maximum)
    value = ns.Value(value, "number")
    if value and value >= minimum and value <= (maximum or 2147483647) and value == math.floor(value) then
        return value
    end
end

function ns.Plain(value, maximum)
    value = ns.Value(value, "string")
    if value and #value <= maximum and value:find("%S") and not value:find("[%c|]") then
        return value
    end
end

function ns.LinkID(link, kind)
    link = ns.Value(link, "string")
    if link and #link <= 2048 then
        return ns.Integer(tonumber(link:match("|H" .. kind .. ":(%d+)") or link:match("^" .. kind .. ":(%d+)")), 1)
    end
end

function ns.Now()
    return ns.Integer(ns.Read(GetServerTime, "number"), 1, 253402300799)
        or ns.Integer(ns.Read(time, "number"), 1, 253402300799)
end

function ns.InCombat()
    if type(InCombatLockdown) ~= "function" then return false end
    local ok, locked = ns.Call(InCombatLockdown)
    return not ok or ns.IsSecret(locked) or (locked ~= nil and locked ~= false)
end

function ns.Report(message)
    if type(print) == "function" then
        print("Forever Atlas: " .. message)
    end
end

function ns.On(event, handle)
    handlers[event] = handlers[event] or {}
    table.insert(handlers[event], handle)
end

function ns.RunObserver(name, capture, ...)
    local ok, problem = pcall(capture, ...)
    if not ok then
        ns.captureFailed = true
        -- A failure in diagnostics must not interrupt the remaining observers or the export.
        pcall(ns.RecordObserverError, name, problem)
    end
    return ok, problem
end

function ns.ObserveEvent(name, event, handle)
    ns.On(event, function(...) ns.RunObserver(name, handle, ...) end)
end

function ns.Flush()
    local queued = pending
    pending, scheduled = {}, false
    if not ns.db then return end
    for _, observer in ipairs(observers) do
        if queued[observer.capture] and ns.Enabled(observer.category) then
            ns.RunObserver(observer.name, observer.capture)
        end
    end
    pcall(ns.FlushObserverErrors)
    if ns.RefreshUI then ns.RefreshUI() end
end

local function queue(capture)
    pending[capture] = true
    if scheduled then return end
    local queued = pending
    scheduled = ns.Call(ns.Api(C_Timer, "After"), 0.35, function()
        if queued == pending then ns.Flush() end
    end)
    if not scheduled then ns.Flush() end
end

function ns.ObserveAs(name, category, capture, ...)
    table.insert(observers, { name = name, category = category, capture = capture })
    for _, event in ipairs({ ... }) do
        ns.ObserveEvent(name, event, function() queue(capture) end)
    end
end

function ns.Observe(category, capture, ...)
    ns.ObserveAs(category, category, capture, ...)
end

function ns.QueueCategory(category)
    for _, observer in ipairs(observers) do
        if observer.category == category then queue(observer.capture) end
    end
end

local capabilities = {}
function ns.Capability(name, available)
    capabilities[name] = available
end

local function refreshCapabilities()
    local flags = { secretValues = type(issecretvalue) == "function" }
    for name, available in pairs(capabilities) do
        local ok, value = ns.RunObserver("probe:" .. name, available)
        flags[name] = ok and not not value
    end
    ns.capabilities = flags
    ns.SetCapabilities(flags)
    if ns.CheckTooltip then ns.CheckTooltip() end
end

local function handleEvent(frame, event, ...)
    if event == "ADDON_LOADED" and ns.Value(..., "string") == addonName and not ns.db then
        if not ns.Initialize() then
            ns.Report(ns.L.chat.savedVariablesChanged)
            return
        end
        for watched in pairs(handlers) do ns.Call(frame.RegisterEvent, frame, watched) end
    end
    if not ns.db then return end
    if event == "ADDON_LOADED" or event == "PLAYER_LOGIN" or event == "PLAYER_ENTERING_WORLD" then
        refreshCapabilities()
    end
    for _, handle in ipairs(handlers[event] or {}) do
        if not pcall(handle, ...) then ns.captureFailed = true end
    end
    pcall(ns.FlushObserverErrors)
end

local frame = ns.Read(CreateFrame, "table", "Frame")
if frame then
    ns.Call(frame.SetScript, frame, "OnEvent", handleEvent)
    ns.Call(frame.RegisterEvent, frame, "ADDON_LOADED")
    ns.Call(frame.RegisterEvent, frame, "PLAYER_ENTERING_WORLD")
end
