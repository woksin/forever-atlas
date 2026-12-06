local _, ns = ...
local L = ns.L.compactPanel
local width, height, pageSize = 410, 346, 6
local bagInterval, ageInterval = 0.35, 5
local frame, scaleText, statusText, scroll, content, groups, previous, nextPage, pageText
local tabs, groupButtons, rows = {}, {}, {}
local tab, section, page, pages = "agenda", "restock", 1, 1
local combatEvent, dragging, bagDirty, elapsedSinceRefresh = false, false, false, 0

local function blocked()
    return combatEvent or ns.InCombat()
end

local function settings()
    return ns.Value(ns.db.settings.compactPanel, "table") or {}
end

local function saveSetting(key, value)
    local saved = settings()
    saved[key] = value
    ns.db.settings.compactPanel = saved
end

local anchors = { TOPLEFT = true, TOP = true, TOPRIGHT = true, LEFT = true, CENTER = true, RIGHT = true,
    BOTTOMLEFT = true, BOTTOM = true, BOTTOMRIGHT = true }

local function place()
    local saved = ns.Value(settings().position, "table")
    if saved then
        local point, anchor = ns.Value(saved.point, "string"), ns.Value(saved.anchor, "string")
        local x, y = ns.Value(saved.x, "number"), ns.Value(saved.y, "number")
        if anchors[point] and anchors[anchor] and x and y and math.abs(x) <= 100000 and math.abs(y) <= 100000 then
            frame:SetPoint(point, UIParent, anchor, x, y)
            return
        end
    end
    frame:SetPoint("CENTER", UIParent)
end

local function stopDrag(save)
    if not dragging then return end
    dragging = false
    frame:StopMovingOrSizing()
    ns.Call(frame.SetUserPlaced, frame, false)
    if not save or blocked() then return end
    local point, relative, anchor, x, y = frame:GetPoint(1)
    if (relative == UIParent or relative == nil) and point and anchor and x and y then
        saveSetting("position", { point = point, anchor = anchor, x = x, y = y })
    end
end

local function scalePreference()
    return ns.Integer(settings().scale, 80, 140) or 100
end

local function applyScale()
    if not frame or not frame:IsShown() or blocked() then return end
    local fit = math.min((UIParent:GetWidth() - 24) / width, (UIParent:GetHeight() - 24) / height)
    local scale = math.max(0.35, math.min(scalePreference() / 100, fit))
    frame:SetScale(scale)
    scaleText:SetText(string.format(L.scale, math.floor(scale * 100 + 0.5)))
end

local function changeScale(step)
    if blocked() then return end
    saveSetting("scale", math.max(80, math.min(140, scalePreference() + step)))
    applyScale()
end

local function label(parent, font)
    local text = parent:CreateFontString(nil, "ARTWORK", font)
    text:SetJustifyH("LEFT")
    text:SetWordWrap(true)
    text:SetNonSpaceWrap(true)
    return text
end

local function paintRow(index, top, title, detail)
    local text = rows[index]
    if not text then
        text = label(content, "GameFontHighlightSmall")
        rows[index] = text
    end
    text:SetPoint("TOPLEFT", 0, -top)
    text:SetPoint("TOPRIGHT", 0, -top)
    text:SetText(detail and (title .. "\n|cffb0c2d4" .. detail .. "|r") or title)
    text:Show()
    return top + math.max(14, text:GetStringHeight()) + 7
end

local function moveScroll(offset)
    local maximum = math.max(0, content:GetHeight() - scroll:GetHeight())
    scroll:SetVerticalScroll(math.max(0, math.min(offset, maximum)))
end

local function refresh(resetScroll)
    if not frame or not frame:IsShown() then return end
    if blocked() then frame:Hide(); return end
    bagDirty, elapsedSinceRefresh = false, 0
    local status, items, format = ns.CompactPanelContent(tab, section)
    statusText:SetText(status)
    local count = items and #items or 0
    pages = math.max(1, math.ceil(count / pageSize))
    page = math.min(page, pages)
    local first = (page - 1) * pageSize + 1
    local top, used = 0, 0
    for i = first, math.min(first + pageSize - 1, count) do
        used = used + 1
        top = paintRow(used, top, format(items[i]))
    end
    if items and count == 0 then
        used = 1
        top = paintRow(used, top, tab == "agenda" and ns.L.dataBroker.noDue or L.empty)
    end
    for i = used + 1, #rows do rows[i]:Hide() end
    if page > 1 then previous:Show() else previous:Hide() end
    if page < pages then nextPage:Show() else nextPage:Hide() end
    pageText:SetText(pages > 1 and string.format(ns.L.paging.page, page, pages) or "")
    local offset = resetScroll and 0 or scroll:GetVerticalScroll()
    content:SetHeight(math.max(1, top))
    moveScroll(offset)
end

local function changePage(step)
    if blocked() then return end
    page = math.max(1, math.min(pages, page + step))
    refresh(true)
end

local function highlight(buttons, selected)
    for key, button in pairs(buttons) do
        if key == selected then button.face:SetColorTexture(0.31, 0.24, 0.14, 1)
        else button.face:SetColorTexture(0.16, 0.19, 0.22, 1) end
    end
end

local function selectTab(newTab, newSection)
    if blocked() then return end
    tab, section, page = newTab, newSection or section, 1
    highlight(tabs, tab)
    highlight(groupButtons, section)
    if tab == "shopping" then groups:Show() else groups:Hide() end
    statusText:SetPoint("TOPLEFT", 12, tab == "shopping" and -95 or -66)
    refresh(true)
end

local function onUpdate(_, elapsed)
    elapsedSinceRefresh = elapsedSinceRefresh + elapsed
    if elapsedSinceRefresh >= (bagDirty and bagInterval or ageInterval) then refresh() end
end

local function buildHeader()
    local heading = CreateFrame("Frame", nil, frame)
    heading:SetPoint("TOPLEFT")
    heading:SetPoint("TOPRIGHT", -86, 0)
    heading:SetHeight(33)
    heading:EnableMouse(true)
    heading:RegisterForDrag("LeftButton")
    heading:SetScript("OnDragStart", function()
        if blocked() then return end
        frame:StartMoving()
        dragging = true
    end)
    heading:SetScript("OnDragStop", function() stopDrag(true) end)
    local title = label(heading, "GameFontNormalLarge")
    title:SetPoint("TOPLEFT", 12, -10)
    title:SetText(L.title)
    ns.Button(frame, 76, 22, ns.L.loginAgenda.dismiss, function() frame:Hide() end):SetPoint("TOPRIGHT", -10, -7)
    tabs.agenda = ns.Button(frame, 94, 23, ns.L.agenda, function() selectTab("agenda") end)
    tabs.agenda:SetPoint("TOPLEFT", 12, -35)
    tabs.shopping = ns.Button(frame, 94, 23, L.shopping, function() selectTab("shopping") end)
    tabs.shopping:SetPoint("LEFT", tabs.agenda, "RIGHT", 4, 0)
    local plus = ns.Button(frame, 22, 22, "+", function() changeScale(10) end)
    plus:SetPoint("TOPRIGHT", -10, -35)
    scaleText = label(frame, "GameFontHighlightSmall")
    scaleText:SetPoint("RIGHT", plus, "LEFT", -5, 0)
    local minus = ns.Button(frame, 22, 22, "−", function() changeScale(-10) end)
    minus:SetPoint("RIGHT", scaleText, "LEFT", -5, 0)
end

local function buildGroups()
    groups = CreateFrame("Frame", nil, frame)
    groups:SetPoint("TOPLEFT", 12, -64)
    groups:SetSize(width - 24, 23)
    local options = { { "restock", L.restock }, { "plan", L.plan }, { "craft", ns.L.craftQueue }, { "route", L.route } }
    for i, option in ipairs(options) do
        local key = option[1]
        local button = ns.Button(groups, 93, 22, option[2], function() selectTab("shopping", key) end)
        button:SetPoint("TOPLEFT", (i - 1) * 97, 0)
        groupButtons[key] = button
    end
end

local function buildList()
    statusText = label(frame, "GameFontHighlightSmall")
    statusText:SetWidth(width - 24)
    scroll = CreateFrame("ScrollFrame", nil, frame)
    scroll:SetPoint("TOPLEFT", statusText, "BOTTOMLEFT", 0, -6)
    scroll:SetPoint("BOTTOMRIGHT", -12, 36)
    content = CreateFrame("Frame", nil, scroll)
    content:SetSize(width - 24, 1)
    scroll:SetScrollChild(content)
    scroll:EnableMouseWheel(true)
    scroll:SetScript("OnMouseWheel", function(self, delta) moveScroll(self:GetVerticalScroll() - delta * 30) end)
    previous = ns.Button(frame, 108, 22, ns.L.paging.previous, function() changePage(-1) end)
    previous:SetPoint("BOTTOMLEFT", 12, 8)
    nextPage = ns.Button(frame, 108, 22, ns.L.paging.next, function() changePage(1) end)
    nextPage:SetPoint("BOTTOMRIGHT", -12, 8)
    pageText = label(frame, "GameFontHighlightSmall")
    pageText:SetPoint("BOTTOM", 0, 14)
end

local function build()
    if blocked() or not UIParent or ForeverAtlasCompactPanel then return end
    frame = ns.Read(CreateFrame, "table", "Frame", "ForeverAtlasCompactPanel", UIParent)
    if not frame then return end
    frame:Hide()
    frame:SetSize(width, height)
    frame:SetFrameStrata("DIALOG")
    frame:SetClampedToScreen(true)
    frame:SetMovable(true)
    frame:EnableMouse(true)
    place()
    local background = frame:CreateTexture(nil, "BACKGROUND")
    background:SetAllPoints()
    background:SetColorTexture(0.09, 0.12, 0.15, 0.98)
    buildHeader()
    buildGroups()
    buildList()
    frame:SetScript("OnUpdate", onUpdate)
    frame:SetScript("OnHide", function() stopDrag(false) end)
    if type(UISpecialFrames) == "table" then table.insert(UISpecialFrames, "ForeverAtlasCompactPanel") end
end

function ns.ToggleCompactPanel()
    if blocked() then ns.Report(ns.L.windowText.afterCombat); return end
    if not frame then build() end
    if not frame then ns.Report(ns.L.windowText.unavailable); return end
    if frame:IsShown() then frame:Hide(); return end
    if blocked() then return end
    frame:Show()
    applyScale()
    selectTab(tab, section)
end

ns.On("BAG_UPDATE", function()
    if tab == "shopping" and section ~= "route" and frame and frame:IsShown() and not blocked() then bagDirty = true end
end)
ns.On("PLAYER_REGEN_DISABLED", function()
    combatEvent = true
    if frame then frame:Hide() end
end)
ns.On("PLAYER_REGEN_ENABLED", function() combatEvent = false end)
ns.On("UI_SCALE_CHANGED", applyScale)
ns.On("DISPLAY_SIZE_CHANGED", applyScale)
