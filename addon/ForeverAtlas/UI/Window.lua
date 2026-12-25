local _, ns = ...
local L = ns.L
local width, height = 616, 490
local window, scroll, inner, header
local buttons, rows = {}, {}
local selected, used, top = "today", 0, 0
local contentTop = -98
local colors = {
    title = { 0.89, 0.72, 0.43 }, text = { 0.91, 0.94, 0.97 }, secondary = { 0.69, 0.76, 0.83 },
    status = { 0.47, 0.82, 0.72 }, satisfied = { 0.51, 0.87, 0.54 },
}

local function paint(frame, layer, r, g, b, a)
    local background = frame:CreateTexture(nil, layer)
    background:SetAllPoints(frame)
    background:SetColorTexture(r, g, b, a)
    return background
end

local function label(parent, font, color)
    local text = parent:CreateFontString(nil, "ARTWORK", font or "GameFontHighlight")
    text:SetTextColor(unpack(colors[color or "text"]))
    text:SetJustifyH("LEFT")
    return text
end

function ns.Button(parent, w, h, title, click)
    local button = CreateFrame("Button", nil, parent)
    button:SetSize(w, h)
    button.face = paint(button, "BACKGROUND", 0.16, 0.19, 0.22, 1)
    button.text = label(button, nil, "title")
    button.text:SetPoint("CENTER")
    button.text:SetText(title)
    button:SetScript("OnClick", click)
    button:SetScript("OnEnter", function(self) self.text:SetTextColor(1, 0.94, 0.81) end)
    button:SetScript("OnLeave", function(self) self.text:SetTextColor(unpack(colors.title)) end)
    return button
end

function ns.Input(parent, w, labelText, maxLetters)
    local holder = CreateFrame("Frame", nil, parent)
    holder:SetSize(w, 46)
    local title = label(holder, "GameFontHighlightSmall", "secondary")
    title:SetPoint("TOPLEFT")
    title:SetText(labelText)
    local input = CreateFrame("EditBox", nil, holder)
    input:SetPoint("BOTTOMLEFT")
    input:SetSize(w, 26)
    input:SetFontObject(GameFontHighlight)
    input:SetTextInsets(8, 8, 2, 2)
    input:SetAutoFocus(false)
    input:SetMaxLetters(maxLetters)
    paint(input, "BACKGROUND", 0.07, 0.10, 0.13, 1)
    input:SetScript("OnEscapePressed", input.ClearFocus)
    input:SetScript("OnEnterPressed", input.ClearFocus)
    holder.input = input
    return holder
end

local function newRow()
    local row = CreateFrame("Button", nil, inner)
    row:SetWidth(width - 42)
    row:SetHeight(21)
    row.text = label(row)
    row.text:SetPoint("TOPLEFT", 7, -3)
    row.text:SetPoint("TOPRIGHT", -7, -3)
    row.text:SetWordWrap(true)
    row.text:SetNonSpaceWrap(true)
    row.fill = paint(row, "BACKGROUND", 0.13, 0.18, 0.23, 1)
    row:SetScript("OnEnter", function(self) if self.action then self.fill:SetColorTexture(0.29, 0.23, 0.15, 1) end end)
    row:SetScript("OnLeave", function(self) self.fill:SetColorTexture(0.13, 0.18, 0.23, 1) end)
    row:SetScript("OnClick", function(self) if self.action then self.action() end end)
    return row
end

local view = {}
local function line(text, color, action, progress)
    used = used + 1
    local row = rows[used] or newRow()
    rows[used] = row
    row.action = action
    row:EnableMouse(action ~= nil)
    row.fill:SetColorTexture(0.13, 0.18, 0.23, 1)
    row.fill:SetShown(action ~= nil or progress ~= nil)
    if progress and progress > 0 then
        if not row.progress then
            row.progress = row:CreateTexture(nil, "BORDER")
            row.progress:SetPoint("TOPLEFT")
            row.progress:SetPoint("BOTTOMLEFT")
            row.progress:SetColorTexture(0.18, 0.34, 0.31, 1)
        end
        row.progress:SetWidth(math.max(1, row:GetWidth() * progress))
        row.progress:Show()
    elseif row.progress then
        row.progress:Hide()
    end
    row:SetPoint("TOPLEFT", 0, -top)
    row.text:SetTextColor(unpack(colors[color or "text"]))
    row.text:SetText(text)
    row:Show()
    local rowHeight = math.max(action and 27 or 20, row.text:GetStringHeight() + 8)
    row:SetHeight(rowHeight)
    top = top + rowHeight + (action and 3 or 0)
end

function view.Text(text) line(text) end
function view.Secondary(text) line(text, "secondary") end
function view.Satisfied(text) line(text, "satisfied") end
function view.Title(text) line(text, "title") end
function view.Action(text, action) line(text, "title", action) end
function view.Progress(text, fraction) line(text, nil, nil, fraction) end

local function moveScroll(amount)
    local maximum = math.max(0, inner:GetHeight() - scroll:GetHeight())
    scroll:SetVerticalScroll(math.max(0, math.min(maximum, scroll:GetVerticalScroll() + amount)))
end

function ns.ApplyScale()
    if not window then return end
    local preferred = ns.Value(ns.Setting("scale"), "number") or 1
    local scale = math.min(preferred, (UIParent:GetWidth() - 30) / width, (UIParent:GetHeight() - 30) / height)
    window:SetScale(math.max(0.35, scale))
end

local function savePosition(self)
    self:StopMovingOrSizing()
    local point, relative, anchor, x, y = self:GetPoint(1)
    if (relative == UIParent or relative == nil) and point and anchor and x and y then
        ns.db.settings.position = { point = point, anchor = anchor, x = x, y = y }
        ns.Touch()
    end
end

local function position(frame)
    local saved = ns.db.settings.position
    if type(saved) == "table" and ns.Call(frame.SetPoint, frame, saved.point, UIParent, saved.anchor, saved.x, saved.y) then return end
    frame:SetPoint("CENTER", UIParent)
end

local function build()
    if ForeverAtlasWindow or not UIParent then return end
    window = CreateFrame("Frame", "ForeverAtlasWindow", UIParent)
    window:SetSize(width, height)
    window:SetFrameStrata("DIALOG")
    window:SetClampedToScreen(true)
    window:SetMovable(true)
    window:EnableMouse(true)
    position(window)
    ns.ApplyScale()
    paint(window, "BACKGROUND", 0.53, 0.40, 0.23, 1)
    local panel = window:CreateTexture(nil, "BORDER")
    panel:SetPoint("TOPLEFT", 1, -1)
    panel:SetPoint("BOTTOMRIGHT", -1, 1)
    panel:SetColorTexture(0.07, 0.10, 0.14, 0.98)
    local banner = CreateFrame("Frame", nil, window)
    banner:SetPoint("TOPLEFT", 1, -1)
    banner:SetPoint("TOPRIGHT", window, "TOPRIGHT", -1, -1)
    banner:SetHeight(58)
    paint(banner, "BACKGROUND", 0.16, 0.18, 0.20, 1)
    banner:EnableMouse(true)
    banner:RegisterForDrag("LeftButton")
    banner:SetScript("OnDragStart", function() if not ns.InCombat() then window:StartMoving() end end)
    banner:SetScript("OnDragStop", function() savePosition(window) end)
    local title = label(banner, "GameFontNormalLarge", "title")
    title:SetPoint("TOPLEFT", 17, -9)
    title:SetText(L.title)
    header = label(banner, "GameFontHighlightSmall", "status")
    header:SetPoint("BOTTOMLEFT", 17, 12)
    local close = ns.Button(banner, 24, 24, "×", function() window:Hide() end)
    close:SetPoint("TOPRIGHT", -9, -8)
    for i, tab in ipairs(ns.tabs) do
        local button = ns.Button(window, 114, 24, L.tabs[tab], function() ns.Open(tab) end)
        button:SetPoint("TOPLEFT", 13 + (i - 1) * 119, -66)
        buttons[tab] = button
    end
    scroll = CreateFrame("ScrollFrame", nil, window)
    scroll:SetPoint("TOPLEFT", 14, contentTop)
    scroll:SetPoint("BOTTOMRIGHT", -14, 42)
    inner = CreateFrame("Frame", nil, scroll)
    inner:SetSize(width - 36, 1)
    scroll:SetScrollChild(inner)
    scroll:EnableMouseWheel(true)
    scroll:SetScript("OnMouseWheel", function(_, direction) moveScroll(-44 * direction) end)
    local up = ns.Button(window, 48, 24, L.windowText.up, function() moveScroll(-92) end)
    local down = ns.Button(window, 48, 24, L.windowText.down, function() moveScroll(92) end)
    down:SetPoint("BOTTOMRIGHT", -14, 10)
    up:SetPoint("RIGHT", down, "LEFT", -4, 0)
    local footer = label(window, "GameFontHighlightSmall", "secondary")
    footer:SetPoint("BOTTOMLEFT", 15, 16)
    footer:SetText(L.windowText.footer)
    window:Hide()
    if type(UISpecialFrames) == "table" then table.insert(UISpecialFrames, "ForeverAtlasWindow") end
    ns.BuildControls(window, contentTop + 4)
    ns.BuildHoldingsSearch(window, contentTop + 4)
end

local adviceElapsed = 0
local adviceReaders = { agenda = ns.CachedAgenda, shopping = function() return ns.ShoppingCachesCurrent() end, raidPrep = ns.CachedRaidPrep,
    sell = function() return ns.SellCachesCurrent() end, route = ns.CachedRoute, goals = ns.CachedGoals, craftQueue = ns.CachedCraftQueue,
    now = function() return ns.NowUnchanged() end }
local function checkVisibleAdvice(self, elapsed)
    adviceElapsed = adviceElapsed + elapsed
    if adviceElapsed < (selected == "hub" and 5 or 1) then return end
    adviceElapsed = 0
    -- Now shows ages, so it is redrawn outside combat even when nothing else changed.
    if selected == "hub" or selected == "session" or (selected == "now" and not ns.InCombat()) then ns.RefreshUI(); return end
    local read = adviceReaders[selected] or ns.TodayAdvice
    if read() then return end
    if ns.InCombat() then self:Hide() else ns.RefreshUI() end
end

function ns.RefreshUI(resetScroll)
    if not window or not window:IsShown() or ns.InCombat() then return end
    local offset = resetScroll == true and 0 or scroll:GetVerticalScroll()
    local inset = math.max(ns.ShowControls(selected), ns.ShowHoldingsSearch(selected))
    scroll:SetPoint("TOPLEFT", 14, contentTop - inset)
    header:SetText((ns.character and ns.CharacterLabel(ns.characterKey) or L.noCharacter) .. "   |   " .. ns.db.gameBuild)
    used, top = 0, 0
    local draw = ns.Panels[selected]
    if selected ~= "more" and ns.TabFor(selected) == "more" then view.Action(L.moreBack, function() ns.Open("more") end) end
    local watchAdvice = draw and draw(view) == true
    window:SetScript("OnUpdate", watchAdvice and checkVisibleAdvice or nil)
    for i = used + 1, #rows do rows[i]:Hide() end
    inner:SetHeight(math.max(top, 1))
    scroll:SetVerticalScroll(math.min(offset, math.max(0, top - scroll:GetHeight())))
end

function ns.Open(tab)
    if ns.InCombat() then ns.Report(L.windowText.afterCombat); return end
    if not window then build() end
    if not window then ns.Report(L.windowText.unavailable); return end
    if tab ~= selected or not window:IsShown() then
        selected = tab
        scroll:SetVerticalScroll(0)
    end
    for key, button in pairs(buttons) do
        if ns.TabFor(selected) == key then button.face:SetColorTexture(0.31, 0.24, 0.14, 1)
        else button.face:SetColorTexture(0.16, 0.19, 0.22, 1) end
    end
    window:Show()
    ns.RefreshUI()
end

function ns.Showing(tab) return window and window:IsShown() and selected == tab end

ns.On("PLAYER_REGEN_ENABLED", ns.RefreshUI)
ns.On("UI_SCALE_CHANGED", ns.ApplyScale)
ns.On("DISPLAY_SIZE_CHANGED", ns.ApplyScale)
