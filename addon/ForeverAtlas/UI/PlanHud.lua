local _, ns = ...
local L = ns.L.planHud
local frame, text, nextStep, nextButton, skipButton, endButton
local progress, observation, debrief
local wanted, combatEvent, dragging

local Progress = {}
Progress.__index = Progress

function ns.NewPlanProgress(steps, now)
    local minutes = 0
    for _, step in ipairs(steps) do minutes = minutes + step.minutes end
    return setmetatable({ steps = steps, index = 1, startedAt = now, deadline = now + steps[1].minutes * 60,
        minutes = minutes, done = 0, skipped = 0 }, Progress)
end

function Progress:View(now, blocked)
    local step = not blocked and self.steps[self.index]
    if not step then return end
    local left = math.max(0, self.deadline - now)
    local announce = left == 0 and not self.announced
    if announce then self.announced = true end
    return step, left, announce
end

function Progress:Advance(now, skip)
    if skip then self.skipped = self.skipped + 1 else self.done = self.done + 1 end
    self.index = self.index + 1
    local step = self.steps[self.index]
    if step then self.deadline, self.announced = now + step.minutes * 60, nil end
    return step ~= nil
end

local function blocked()
    return combatEvent or ns.InCombat()
end

local function stopMoving(save)
    if not dragging then return end
    dragging = nil
    frame:StopMovingOrSizing()
    ns.Call(frame.SetUserPlaced, frame, false)
    if not save or blocked() then return end
    local x, y = frame:GetCenter()
    local parentX, parentY = UIParent:GetCenter()
    if x and y and parentX and parentY then
        ns.db.settings.planHudPosition = { x = x - parentX, y = y - parentY }
        ns.Touch()
    end
end

local function refresh()
    if not frame then return end
    local hidden = blocked() or not wanted
    local now = not hidden and ns.Now()
    local step, left, announce
    if progress then step, left, announce = progress:View(now, hidden or not now) end
    if hidden then frame:Hide(); return end
    if step then
        text:SetText(string.format(L.step, progress.index, #progress.steps, step.title, math.floor(left / 60), left % 60))
        local upcoming = progress.steps[progress.index + 1]
        nextStep:SetText(upcoming and string.format(L.upcoming, upcoming.title) or "")
        nextButton:Show(); skipButton:Show(); endButton:Show()
        if announce then ns.Report(string.format(L.expired, step.title)) end
    else
        text:SetText(debrief or ns.L.unknown)
        nextStep:SetText("")
        nextButton:Hide(); skipButton:Hide(); endButton:Hide()
    end
    frame:Show()
end

local function finish(now)
    local receipt, coin, xp = ns.PlayReceiptReading()
    local sameReceipt = receipt and receipt == observation.receipt
    local coinDelta = sameReceipt and coin and observation.coin and coin - observation.coin or nil
    local xpDelta = sameReceipt and xp and observation.xp and xp - observation.xp or nil
    debrief = string.format(L.debrief, progress.minutes, ns.Duration(now - progress.startedAt), ns.Copper(coinDelta),
        xpDelta and tostring(xpDelta) or ns.L.unknown, progress.done, progress.skipped)
    progress, observation = nil, nil
    ns.Report(debrief)
end

function ns.OnFarmSessionEnded(now)
    if progress then finish(now); refresh() end
end

local function advance(skip)
    if blocked() or not progress then return end
    local now = ns.Now()
    if not now then return end
    if not progress:Advance(now, skip) then finish(now) end
    refresh()
end

local function button(label, width, x, click)
    local control = CreateFrame("Button", nil, frame, "UIPanelButtonTemplate")
    control:SetSize(width, 22)
    control:SetPoint("BOTTOMLEFT", frame, "BOTTOMLEFT", x, 8)
    control:SetText(label)
    control:SetScript("OnClick", click)
    return control
end

local function label(anchor, y)
    local line = frame:CreateFontString(nil, "OVERLAY", "GameFontNormal")
    line:SetPoint(anchor, frame, "TOPLEFT", 10, y)
    line:SetWidth(300)
    line:SetJustifyH("LEFT")
    return line
end

local function create()
    frame = CreateFrame("Frame", nil, UIParent)
    frame:Hide()
    frame:SetSize(320, 156)
    frame:SetMovable(true)
    frame:SetClampedToScreen(true)
    frame:EnableMouse(true)
    frame:RegisterForDrag("LeftButton")
    local saved = ns.Value(ns.db.settings.planHudPosition, "table")
    local x, y = saved and ns.Value(saved.x, "number"), saved and ns.Value(saved.y, "number")
    if not (x and y and math.abs(x) <= 100000 and math.abs(y) <= 100000) then x, y = 0, 0 end
    frame:SetPoint("CENTER", UIParent, "CENTER", x, y)
    local background = frame:CreateTexture(nil, "BACKGROUND")
    background:SetAllPoints()
    background:SetColorTexture(0.05, 0.05, 0.05, 0.9)
    frame:SetScript("OnDragStart", function()
        if not blocked() then dragging = true; frame:StartMoving() end
    end)
    frame:SetScript("OnDragStop", function() stopMoving(true) end)
    frame:SetScript("OnHide", function() stopMoving(false) end)
    label("TOPLEFT", -8):SetText(L.title)
    text = label("TOPLEFT", -30)
    nextStep = label("TOPLEFT", -88)
    nextButton = button(L.next, 65, 10, function() advance(false) end)
    skipButton = button(L.skip, 90, 80, function() advance(true) end)
    endButton = button(L.finish, 125, 175, function()
        local now = not blocked() and ns.Now()
        if now and progress then finish(now); refresh() end
    end)
    local since = 0
    frame:SetScript("OnUpdate", function(_, elapsed)
        if blocked() then frame:Hide(); return end
        since = since + elapsed
        if progress and since >= 1 then since = 0; refresh() end
    end)
end

function ns.TogglePlanHud()
    if blocked() then return end
    wanted = not wanted
    if wanted and not progress and not debrief then
        local steps, status = ns.CachedSessionPlan()
        local now = ns.Now()
        if steps and now then
            local receipt, coin, xp = ns.PlayReceiptReading()
            progress = ns.NewPlanProgress(steps, now)
            observation = { receipt = receipt, coin = coin, xp = xp }
        else
            wanted = false
            ns.Report(status == "missing" and L.missing or L.unavailable)
            return
        end
    end
    if wanted and not frame then create() end
    refresh()
end

ns.On("PLAYER_REGEN_DISABLED", function() combatEvent = true; refresh() end)
ns.On("PLAYER_REGEN_ENABLED", function() combatEvent = false; refresh() end)
