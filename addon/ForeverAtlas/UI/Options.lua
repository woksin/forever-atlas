local addonName, ns = ...
local L = ns.L
local text = L.options
local canvas, resize, refreshChecks
local pending

local function accountToggle(key, inverted, apply)
    local function save(value)
        ns.SetSetting(key, value, nil, true)
        if apply then apply() end
    end
    local function get()
        local value = ns.Setting(key, nil, true)
        if inverted then return not value end
        return value == true
    end
    return get,
        function(enabled) save(enabled ~= inverted) end, function() save(nil) end
end

local function collectionToggle(key)
    return function() return ns.CollectionEnabled(key) end,
        function(enabled) ns.SetCollectionEnabled(key, enabled) end,
        function() ns.SetCollectionEnabled(key, true) end
end

local function tooltipToggle(key)
    return function() return ns.TooltipEnabled(key, true) end,
        function(enabled) ns.SetSetting("tooltips", enabled, key, true) end,
        function() ns.SetSetting("tooltips", nil, key, true) end
end

local function playersMetEnabled()
    return ns.db.settings.playersMet == true
end

local function addRows(heading, note, toggle)
    heading(text.account)
    note(text.scope)
    toggle(text.agenda, text.agendaNote, accountToggle("agendaLoginPanel", false))
    toggle(text.raidNotice, text.raidNoticeNote, accountToggle("raidPrepLoginNotice", false))
    toggle(text.playedRequest, text.playedRequestNote, accountToggle("requestPlayedOnLogin", false))
    toggle(text.dingSplit, text.dingSplitNote, accountToggle("hideDingSplit", true))
    toggle(text.launcher, text.launcherNote, accountToggle("hideLauncher", true, ns.UpdateLauncher))

    heading(L.settingsPanel.categories)
    note(text.collectionNote)
    for _, row in ipairs(ns.collectionOrder) do
        local key, title = row[1], row[2]
        toggle(title, text.records[key], collectionToggle(key))
    end
    toggle(L.playersMet.enable, L.playersMet.note, playersMetEnabled, ns.SetPlayersMet, function()
        if playersMetEnabled() then ns.SetPlayersMet(false) end
    end)

    heading(L.settingsPanel.tooltips)
    note(L.settingsPanel.overlap)
    for _, row in ipairs(ns.tooltipOrder) do
        local key, title = row[1], row[2]
        toggle(title, text.lines[key], tooltipToggle(key))
    end
    toggle(text.itemLevel, text.itemLevelNote, accountToggle("tooltipItemLevel", false))
end

local function changed()
    ns.Touch()
    ns.RefreshUI()
    ns.RefreshOptions()
end

local function label(parent, font, value)
    local line = parent:CreateFontString(nil, "ARTWORK", font)
    line:SetJustifyH("LEFT")
    line:SetWordWrap(true)
    line:SetText(value)
    return line
end

local function resetControls(resets)
    local confirming = false
    local warning = label(canvas, "GameFontHighlightSmall", text.resetWarning)
    warning:SetPoint("BOTTOMLEFT", 16, 47)
    warning:SetPoint("BOTTOMRIGHT", -16, 47)
    local confirm, cancel
    local function setConfirming(value)
        confirming = value
        confirm.text:SetText(value and text.confirmReset or text.reset)
        cancel:SetShown(value)
        warning:SetShown(value)
    end
    confirm = ns.Button(canvas, 190, 24, text.reset, function()
        if ns.InCombat() then return end
        if playersMetEnabled() and not confirming then setConfirming(true); return end
        setConfirming(false)
        for _, reset in ipairs(resets) do reset() end
        changed()
    end)
    confirm:SetPoint("BOTTOMLEFT", 16, 16)
    cancel = ns.Button(canvas, 95, 24, text.cancelReset, function() setConfirming(false) end)
    cancel:SetPoint("LEFT", confirm, "RIGHT", 8, 0)
    canvas:HookScript("OnHide", function() setConfirming(false) end)
    setConfirming(false)
    return warning
end

local function build()
    local scroll = CreateFrame("ScrollFrame", addonName .. "OptionsScroll", canvas, "UIPanelScrollFrameTemplate")
    scroll:SetPoint("TOPLEFT", 16, -16)
    local content = CreateFrame("Frame", nil, scroll)
    content:SetSize(1, 1)
    scroll:SetScrollChild(content)
    local lines, checks, resets = {}, {}, {}
    local function add(font, value, indent, gap, check)
        local line = label(content, font, value)
        lines[#lines + 1] = { line = line, indent = indent, gap = gap, check = check }
        return line
    end
    addRows(function(title)
        add("GameFontNormalLarge", title, 0, 8)
    end, function(note)
        add("GameFontHighlightSmall", note, 0, 5)
    end, function(title, note, get, set, reset)
        local check = CreateFrame("CheckButton", nil, content, "UICheckButtonTemplate")
        local titleLine = add("GameFontNormal", title, 29, 7, check)
        check:SetPoint("TOPRIGHT", titleLine, "TOPLEFT", 0, 7)
        check:SetScript("OnClick", function(self)
            if ns.InCombat() then self:SetChecked(get()); return end
            set(not not self:GetChecked())
            changed()
        end)
        add("GameFontHighlightSmall", note, 29, 8)
        checks[#checks + 1] = function() check:SetChecked(get()) end
        resets[#resets + 1] = reset
    end)
    local warning = resetControls(resets)
    scroll:SetPoint("BOTTOMRIGHT", warning, "TOPRIGHT", -20, 8)
    resize = function()
        local width = scroll:GetWidth()
        if ns.InCombat() or width < 48 then return end
        content:SetWidth(width)
        local y = 0
        for _, entry in ipairs(lines) do
            -- Give wrapped labels both horizontal anchors at the same height.
            entry.line:SetPoint("TOPLEFT", content, "TOPLEFT", entry.indent, -y)
            entry.line:SetPoint("TOPRIGHT", content, "TOPRIGHT", -6, -y)
            y = y + math.max(entry.check and 18 or 0, entry.line:GetStringHeight()) + entry.gap
        end
        content:SetHeight(y)
    end
    scroll:HookScript("OnSizeChanged", resize)
    refreshChecks = function()
        for _, check in ipairs(checks) do check() end
    end
end

function ns.RefreshOptions()
    if refreshChecks and canvas:IsVisible() and not ns.InCombat() then refreshChecks() end
end

local function show()
    if ns.InCombat() then return end
    if not refreshChecks then build() end
    resize()
    ns.RefreshOptions()
end

local function register()
    if not pending or ns.InCombat() then return end
    pending = false
    local registerCanvas = ns.Api(Settings, "RegisterCanvasLayoutCategory")
    local registerCategory = ns.Api(Settings, "RegisterAddOnCategory")
    local modern = registerCanvas and registerCategory
    local legacy = ns.Value(InterfaceOptions_AddCategory, "function")
    if not modern and not legacy then return end
    canvas = ns.Read(CreateFrame, "table", "Frame")
    if not canvas then return end
    canvas.name = text.category
    canvas:Hide()
    canvas:HookScript("OnShow", show)
    if modern then
        registerCategory(registerCanvas(canvas, canvas.name))
    else
        legacy(canvas)
    end
end

ns.On("PLAYER_LOGIN", function() pending = true; register() end)
ns.On("PLAYER_REGEN_ENABLED", function()
    register()
    if canvas and canvas:IsVisible() then show() end
end)
