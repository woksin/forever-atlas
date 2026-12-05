local _, ns = ...
local L = ns.L
local brokerName, defaultAngle = "ForeverAtlas", 225
local fallback, icon, started
local dragAngle

local function open(_, button)
    ns.Open(button == "RightButton" and "settings" or "hub")
end

local function positionSettings(settings)
    local saved = ns.Value(settings.launcherPosition, "table")
    if not saved then
        saved = {}
        settings.launcherPosition = saved
    end
    local angle = ns.Value(saved.minimapPos, "number")
    if not (angle and angle >= 0 and angle < 360) then saved.minimapPos = defaultAngle end
    return saved
end

local function registerBroker(saved, hidden)
    local getLibrary = ns.Api(LibStub, "GetLibrary")
    local broker = ns.Read(getLibrary, "table", LibStub, "LibDataBroker-1.1", true)
    local minimapIcon = ns.Read(getLibrary, "table", LibStub, "LibDBIcon-1.0", true)
    if not broker or not minimapIcon or not ns.Api(minimapIcon, "Register")
        or not ns.Api(minimapIcon, "Show") or not ns.Api(minimapIcon, "Hide") then return end
    saved.hide = hidden or nil
    local data = ns.Read(ns.Api(broker, "NewDataObject"), "table", broker, brokerName, {
        type = "launcher", label = L.title, text = L.title, icon = "Interface\\Icons\\INV_Misc_Book_09", OnClick = open,
        OnTooltipShow = ns.AtlasBrokerTooltip,
    })
    if data and ns.Call(minimapIcon.Register, minimapIcon, brokerName, data, saved) then return minimapIcon end
end

local function place(button, angle)
    local r = math.rad(angle)
    button:ClearAllPoints()
    button:SetPoint("CENTER", Minimap, "CENTER",
        math.cos(r) * Minimap:GetWidth() / 2, math.sin(r) * Minimap:GetHeight() / 2)
end

local function stopDrag(button)
    button:SetScript("OnUpdate", nil)
    dragAngle = nil
end

local function moveDrag(button)
    if ns.InCombat() then stopDrag(button); return end
    local ok, x, y = ns.Call(GetCursorPosition)
    local centered, centerX, centerY = ns.Call(Minimap.GetCenter, Minimap)
    local scale = ns.Read(Minimap.GetEffectiveScale, "number", Minimap)
    local atan2 = ns.Api(math, "atan2")
    if not ok or not centered or not scale or scale <= 0 or not atan2 then return end
    x, y = ns.Value(x, "number"), ns.Value(y, "number")
    centerX, centerY = ns.Value(centerX, "number"), ns.Value(centerY, "number")
    if not x or not y or not centerX or not centerY then return end
    local dx, dy = x / scale - centerX, y / scale - centerY
    if dx == 0 and dy == 0 then return end
    dragAngle = math.deg(atan2(dy, dx)) % 360
    place(button, dragAngle)
end

local function createFallback()
    local button = ns.Button(Minimap, 28, 22, "FA", open)
    button:SetFrameStrata("MEDIUM")
    button:SetClampedToScreen(true)
    button:RegisterForClicks("LeftButtonUp", "RightButtonUp")
    button:RegisterForDrag("LeftButton")
    button:SetScript("OnDragStart", function(self)
        if not ns.InCombat() then self:SetScript("OnUpdate", moveDrag) end
    end)
    button:SetScript("OnDragStop", function(self)
        if dragAngle and not ns.InCombat() then
            positionSettings(ns.db.settings).minimapPos = dragAngle
            ns.Touch()
        end
        stopDrag(self)
    end)
    local function hideTooltip(self)
        if GameTooltip and GameTooltip:IsOwned(self) then GameTooltip:Hide() end
    end
    button:SetScript("OnEnter", function(self)
        if not GameTooltip then return end
        GameTooltip:SetOwner(self, "ANCHOR_LEFT")
        ns.AtlasBrokerTooltip(GameTooltip)
        GameTooltip:Show()
    end)
    button:SetScript("OnLeave", hideTooltip)
    button:SetScript("OnHide", function(self) hideTooltip(self); stopDrag(self) end)
    return button
end

function ns.UpdateLauncher()
    if not ns.db or ns.InCombat() or not Minimap then return end
    local settings = ns.db.settings
    local hidden = not not settings.hideLauncher
    local saved = positionSettings(settings)
    icon = icon or registerBroker(saved, hidden)
    if icon then
        if fallback then fallback:Hide() end
        ns.Call(hidden and icon.Hide or icon.Show, icon, brokerName)
    elseif hidden then
        if fallback then fallback:Hide() end
    elseif type(CreateFrame) == "function" then
        fallback = fallback or createFallback()
        place(fallback, saved.minimapPos)
        fallback:Show()
    end
end

ns.On("PLAYER_LOGIN", function() started = true; ns.UpdateLauncher() end)
ns.On("ADDON_LOADED", function() if started and not icon then ns.UpdateLauncher() end end)
ns.On("PLAYER_REGEN_ENABLED", ns.UpdateLauncher)
