local _, ns = ...
local L = ns.L.loginAgenda
local day, rateLimit, maxDates = 86400, 60, 5
local enteredWorld

local function datedRows(cache, now)
    local rows = {}
    for _, item in ipairs(cache.items) do
        local kind = item.kind
        if item.at > now and item.at <= now + day and not ns.AgendaItemStale(item, now)
            and (kind == "profession-cooldown" or kind == "lockout-reset" or kind == "mail-expiry" or kind == "timer-due") then
            rows[#rows + 1] = string.format(L.dateRow, ns.AgendaItemLabel(item), ns.AgendaTime(item.at))
            if #rows == maxDates then break end
        end
    end
    return rows
end

local function checklistRow(row, now)
    local kind, at = row.kind, row.evidenceAt
    local stale = row.stale or (at and now - at > (kind == "mail" and 3 or 7) * day)
        or (kind == "mail" and row.at <= now)
    local title = (stale or not at) and L.verify[kind] or nil
    title = title or L.rows[kind]
    if kind == "mail" then title = string.format(title, ns.AgendaTime(row.at))
    elseif kind == "bags" then title = string.format(title, row.free, row.total)
    elseif row.label then title = string.format(title, row.label) end
    return string.format(L.evidenceRow, title, ns.AgendaEvidenceAge(at, now)) .. (stale and L.stale or "")
end

local function display(age, dates, checklist)
    if not UIParent or type(CreateFrame) ~= "function" or ns.InCombat() then return end
    local width = math.min(420, UIParent:GetWidth() - 30)
    local height = math.min(330, UIParent:GetHeight() - 30)
    if width < 240 or height < 160 then return end
    local frame = CreateFrame("Frame", nil, UIParent)
    frame:SetSize(width, height)
    frame:SetPoint("TOP", UIParent, "TOP", 0, -88)
    frame:SetFrameStrata("DIALOG")
    frame:SetClampedToScreen(true)
    local background = frame:CreateTexture(nil, "BACKGROUND")
    background:SetAllPoints()
    background:SetColorTexture(0.09, 0.12, 0.15, 0.97)

    local title = frame:CreateFontString(nil, "ARTWORK", "GameFontNormalLarge")
    title:SetPoint("TOPLEFT", 12, -12)
    title:SetText(L.title)
    local dismiss = ns.Button(frame, 88, 24, L.dismiss, function() frame:Hide() end)
    dismiss:SetPoint("TOPRIGHT", -8, -8)

    local scroll = CreateFrame("ScrollFrame", nil, frame)
    scroll:SetPoint("TOPLEFT", 12, -40)
    scroll:SetPoint("BOTTOMRIGHT", -12, 9)
    scroll:EnableMouseWheel(true)
    local content = CreateFrame("Frame", nil, scroll)
    content:SetSize(width - 24, 1)
    scroll:SetScrollChild(content)
    local top = 0
    local function add(text, heading)
        local label = content:CreateFontString(nil, "ARTWORK", heading and "GameFontNormal" or "GameFontHighlightSmall")
        label:SetPoint("TOPLEFT", 0, -top)
        label:SetPoint("TOPRIGHT", 0, -top)
        label:SetJustifyH("LEFT")
        label:SetWordWrap(true)
        label:SetNonSpaceWrap(true)
        label:SetText(text)
        top = top + math.max(14, label:GetStringHeight()) + 5
    end
    add(age)
    if dates then
        add(L.dates, true)
        if #dates == 0 then add(L.noDates) end
        for _, row in ipairs(dates) do add(row) end
        add(L.checklist, true)
        if not checklist then
            add(L.checklistUnavailable)
        else
            if #checklist == 0 then add(L.noChecklist) end
            for _, row in ipairs(checklist) do add(row) end
        end
    end
    content:SetHeight(top)
    scroll:SetScript("OnMouseWheel", function(self, delta)
        local maximum = math.max(0, content:GetHeight() - self:GetHeight())
        self:SetVerticalScroll(math.min(maximum, math.max(0, self:GetVerticalScroll() - delta * 32)))
    end)
    frame:SetHeight(math.min(height, math.max(100, top + 50)))
    return true
end

local function show()
    if ns.Setting("agendaLoginPanel") ~= true then return end
    local settings = ns.db.settings
    local status, generated = ns.CacheSummary("agenda")
    if status ~= "ready" and status ~= "expired" then return end
    local now = ns.Now()
    if not now or not generated or now < generated then return end
    local last = ns.Integer(settings.agendaLoginPanelShownAt, 1, now)
    if last and now - last < rateLimit then return end
    local age = string.format(L.cacheAge, ns.RelativeAge(now - generated))
    local shown
    if status == "expired" then
        shown = display(age .. L.expired)
    else
        local cache = ns.CachedAgenda()
        if not cache then return end
        local checklist = cache.checklist and {}
        for _, row in ipairs(cache.checklist or {}) do checklist[#checklist + 1] = checklistRow(row, now) end
        shown = display(age, datedRows(cache, now), checklist)
    end
    if shown then settings.agendaLoginPanelShownAt = now end
end

ns.On("PLAYER_ENTERING_WORLD", function()
    if enteredWorld then return end
    enteredWorld = true
    if ns.Setting("agendaLoginPanel") ~= true then return end
    -- Wait for identity observers; the same gate also prevents zoning from reopening a dismissed panel.
    if not ns.Call(ns.Api(C_Timer, "After"), 1, show) then show() end
end)
