-- Unverified in a live Forever client
local addonName, ns = ...

local handlers = {}
local observers = {}
local pending = {}
local scheduled = false

function ns.IsSecret(value)
    return type(issecretvalue) == "function" and issecretvalue(value)
end

function ns.Value(value, kind)
    if not ns.IsSecret(value) and type(value) == kind then
        return value
    end
end

function ns.Read(api, kind, ...)
    if type(api) == "function" then
        return ns.Value(api(...), kind)
    end
end

function ns.Integer(value, minimum)
    value = ns.Value(value, "number")
    if value and value >= minimum and value < math.huge and value == math.floor(value) then
        return value
    end
end

function ns.Now()
    return ns.Integer(ns.Read(time, "number"), 1)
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

function ns.Flush()
    local captures = pending
    pending = {}
    scheduled = false
    for _, observer in ipairs(observers) do
        if captures[observer.capture] then
            observer.capture()
        end
    end
end

local function queue(capture)
    pending[capture] = true
    if scheduled then
        return
    end
    local timer = ns.Value(C_Timer, "table")
    if timer and type(timer.After) == "function" then
        scheduled = true
        local captures = pending
        timer.After(1, function()
            if captures == pending then
                ns.Flush()
            end
        end)
    else
        ns.Flush()
    end
end

function ns.Observe(capture, ...)
    table.insert(observers, { capture = capture })
    for _, event in ipairs({ ... }) do
        ns.On(event, function()
            queue(capture)
        end)
    end
end

local function loadCapabilities()
    ns.capabilities = {
        containers = ns.Value(C_Container, "table") ~= nil,
        professions = ns.Value(C_TradeSkillUI, "table") ~= nil,
        secretValues = type(issecretvalue) == "function",
    }
end

local function dispatch(frame, event, ...)
    if event == "ADDON_LOADED" then
        if ns.Value(..., "string") ~= addonName then
            return
        end
        loadCapabilities()
        if not ns.Initialize() then
            ns.Report("SavedVariables unavailable or unsupported; existing data was not changed.")
            return
        end
        for watched in pairs(handlers) do
            pcall(frame.RegisterEvent, frame, watched)
        end
    elseif ns.db then
        if event == "PLAYER_LOGIN" then
            loadCapabilities()
        end
        for _, handle in ipairs(handlers[event] or {}) do
            handle(...)
        end
    end
end

if type(CreateFrame) == "function" then
    local frame = CreateFrame("Frame")
    if frame and type(frame.SetScript) == "function" and type(frame.RegisterEvent) == "function" then
        frame:SetScript("OnEvent", dispatch)
        pcall(frame.RegisterEvent, frame, "ADDON_LOADED")
    end
end
