local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read, label = slots.Call, slots.Read, slots.Label
local width, pageSize, rowHeight, panelHeight = 392, 4, 48, 338
local panel, mailboxOpen, cache, bagsChanged
local page = 1
local highlighted

local function enabled()
    return mailboxOpen and ns.db and ns.db.settings.mailHelper == true
end

local function activeCache()
    if enabled() then return ns.CachedMail() end
end

local function clearHighlight()
    highlighted = nil
    if panel then call(panel.overlay, "Hide") end
end

local function clearSelection()
    clearHighlight()
    if not panel or not panel.recipient then return end
    panel.recipient.value = nil
    call(panel.recipient, "ClearFocus")
    call(panel.recipient, "SetText", "")
    call(panel.recipient, "Hide")
    call(panel.copy, "Hide")
end

local function readBags()
    if ns.Enabled("bags") then return ns.ReadBags() end
end

local function matchingSlot(bags, row)
    if not bags then return end
    for _, stack in ipairs(bags.items) do
        local status = stack.bound == true and "bound" or stack.bound == false and "ready" or "binding-unknown"
        if row.itemId == stack.itemId and row.status == status then
            local bag, slot = stack.location:match("^bag:(%d+):(%d+)$")
            if bag and slot then return { bag = tonumber(bag), slot = tonumber(slot) } end
        end
    end
end

local function selectRow(row)
    if ns.InCombat() or not panel or not read(panel, "IsVisible", "boolean") then return end
    if not cache or activeCache() ~= cache then ns.RefreshMail(); return end
    clearSelection()
    if row.status == "reserve-held" then
        call(panel.notice, "SetText", "")
        return
    end
    local item = matchingSlot(readBags(), row)
    if item then highlighted = slots.Highlight(panel.overlay, item) end
    call(panel.notice, "SetText", highlighted and "" or L.mailSlotUnavailable)
    if row.status == "ready" and panel.recipient then
        panel.recipient.value = row.destination
        if call(panel.recipient, "SetText", row.destination) then
            call(panel.copy, "Show")
            call(panel.recipient, "Show")
        end
    end
end

local function makeRow(frame, previous)
    local row = ns.Read(CreateFrame, "table", "Button", nil, frame)
    if not row then return end
    if previous then call(row, "SetPoint", "TOPLEFT", previous, "BOTTOMLEFT", 0, -3)
    else call(row, "SetPoint", "TOPLEFT", frame, "TOPLEFT", 8, -51) end
    call(row, "SetSize", width - 16, rowHeight)
    call(row, "SetHighlightTexture", "Interface\\Buttons\\UI-Listbox-Highlight2", "ADD")
    row.title = label(row, "GameFontNormal", 5, -3, false)
    row.detail = label(row, "GameFontHighlightSmall", 5, -18, false)
    row.bags = label(row, "GameFontHighlightSmall", 5, -32, false)
    row.context = label(row, "GameFontHighlightSmall", 5, -46, true)
    if not (row.title and row.detail and row.bags and row.context and slots.Paint(row, 0.16, 0.19, 0.22, 1)) then return end
    call(row, "SetScript", "OnClick", function() if row.item then selectRow(row.item) end end)
    return row
end

local function footerLabel(frame, x, y, wrap)
    local text = label(frame, "GameFontHighlightSmall", x, 0, wrap)
    call(text, "ClearAllPoints")
    call(text, "SetPoint", "TOPLEFT", frame, "BOTTOMLEFT", x, y)
    call(text, "SetPoint", "TOPRIGHT", frame, "BOTTOMRIGHT", -x, y)
    return text
end

local function editBox(frame)
    -- ExportAudience: Private. Copy into the player’s own game form.
    local edit = ns.Read(CreateFrame, "table", "EditBox", nil, frame, "InputBoxTemplate")
    if not edit then return end
    call(edit, "Hide")
    if not call(edit, "SetAutoFocus", false) then return end
    call(edit, "SetSize", 239, 22)
    call(edit, "SetPoint", "TOPRIGHT", frame, "BOTTOMRIGHT", -11, 53)
    call(edit, "SetScript", "OnEditFocusGained", function(self) call(self, "HighlightText") end)
    local function release(self) call(self, "ClearFocus") end
    call(edit, "SetScript", "OnEscapePressed", release)
    call(edit, "SetScript", "OnEnterPressed", release)
    call(edit, "SetScript", "OnTextChanged", function(self, userInput)
        if ns.Value(userInput, "boolean") then call(self, "SetText", self.value or "") end
    end)
    return edit
end

local function update(self, elapsed)
    self.elapsed = self.elapsed + (ns.Value(elapsed, "number") or 0)
    if self.elapsed < 0.25 then return end
    self.elapsed = 0
    if bagsChanged or activeCache() ~= cache then ns.RefreshMail()
    elseif highlighted and not slots.HighlightVisible(highlighted) then clearHighlight() end
end

local function pageButton(frame, anchor, x, text, delta)
    return slots.PageButton(frame, anchor, x, text, function()
        page = page + delta
        ns.RefreshMail()
    end)
end

local function build(mailbox)
    local frame = ns.Read(CreateFrame, "table", "Frame", nil, mailbox)
    if not frame then return end
    call(frame, "Hide")
    if not call(frame, "SetPoint", "TOPLEFT", mailbox, "TOPRIGHT", 4, -12) then return end
    call(frame, "SetSize", width, panelHeight)
    call(frame, "SetClampedToScreen", true)
    call(frame, "SetFrameStrata", "DIALOG")
    if not slots.Paint(frame, 0.08, 0.11, 0.14, 0.98) then return end
    local title = label(frame, "GameFontNormal", 10, -9, false)
    local intro = label(frame, "GameFontHighlightSmall", 10, -27, true)
    frame.notice = footerLabel(frame, 10, 79, true)
    if not (title and intro and frame.notice) then return end
    call(title, "SetText", L.mail)
    call(intro, "SetText", L.mailIntro)
    frame.rows = {}
    for i = 1, pageSize do
        frame.rows[i] = makeRow(frame, frame.rows[i - 1])
        if not frame.rows[i] then return end
    end
    frame.previous = pageButton(frame, "BOTTOMLEFT", 8, L.mailPrevious, -1)
    frame.next = pageButton(frame, "BOTTOMRIGHT", -8, L.mailNext, 1)
    if not (frame.previous and frame.next) then return end
    frame.overlay = slots.HighlightOverlay(frame)
    frame.recipient = editBox(frame)
    if frame.recipient then
        frame.copy = footerLabel(frame, 10, 49, false)
        call(frame.copy, "SetText", L.mailCopy)
        call(frame.copy, "Hide")
    end
    frame.elapsed = 0
    call(frame, "SetScript", "OnUpdate", update)
    call(frame, "SetScript", "OnHide", clearSelection)
    return frame
end

local function bagCounts()
    local bags, counts = readBags(), {}
    if not bags then return end
    for _, item in ipairs(bags.items) do counts[item.itemId] = (counts[item.itemId] or 0) + item.quantity end
    return counts, bags.completeness == "complete"
end

local function contextText(item)
    local lines = {}
    if item.keepNote then lines[#lines + 1] = string.format(L.mailKeepNote, item.keepNote)
    elseif item.keepReason then lines[#lines + 1] = L.mailKeepReasons[item.keepReason] end
    if item.neededByPlan ~= nil then
        lines[#lines + 1] = item.planName and string.format(L.mailPlanNeed, item.planName, item.neededByPlan)
            or string.format(L.mailUnnamedPlanNeed, item.neededByPlan)
    end
    if item.sentFromBags then lines[#lines + 1] = string.format(L.mailSentFromBags, item.sentFromBags) end
    return table.concat(lines, "\n")
end

local function render(row, item, counts, complete)
    row.item = item
    if not item then call(row, "Hide"); return 0 end
    local count = counts and (counts[item.itemId] or 0)
    local live = count and string.format(complete and L.mailBagCount or L.mailBagPartial, count) or L.mailBagUnknown
    local detail = item.status == "reserve-held" and string.format(L.mailReserveRow, item.quantity)
        or string.format(L.mailRow, item.quantity, item.destination, L.mailStatuses[item.status])
    local context = contextText(item)
    call(row.title, "SetText", item.name)
    call(row.detail, "SetText", detail)
    call(row.bags, "SetText", live)
    call(row.context, "SetText", context)
    call(row, "Show")
    local extra = 0
    if context ~= "" then
        local height = read(row.context, "GetStringHeight", "number")
        extra = height and height > 0 and math.ceil(height) or 96
    end
    call(row, "SetHeight", rowHeight + extra)
    return extra
end

function ns.RefreshMail()
    bagsChanged = false
    clearSelection()
    local mailbox = enabled() and ns.Value(MailFrame, "table")
    if not mailbox then
        cache, page = nil, 1
        call(panel, "Hide")
        if panel then
            for _, row in ipairs(panel.rows) do row.item = nil end
        end
        return
    end
    panel = panel or build(mailbox)
    if not panel then return end
    cache = activeCache()
    local items = cache and cache.items or {}
    local counts, complete
    if #items > 0 then counts, complete = bagCounts() end
    page = math.max(1, math.min(page, math.ceil(#items / pageSize)))
    local height = panelHeight
    for i, row in ipairs(panel.rows) do
        height = height + render(row, items[(page - 1) * pageSize + i], counts, complete)
    end
    call(panel, "SetHeight", height)
    call(panel.notice, "SetText", not cache and L.mailUnavailable or #items == 0 and L.mailEmpty or "")
    call(panel.previous, "SetShown", page > 1)
    call(panel.next, "SetShown", page * pageSize < #items)
    call(panel, "Show")
end

local function close()
    mailboxOpen = false
    ns.RefreshMail()
end

ns.On("MAIL_SHOW", function()
    mailboxOpen, page = true, 1
    ns.RefreshMail()
    if enabled() and not ns.Value(MailFrame, "table") then
        ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshMail)
    end
end)
ns.On("MAIL_CLOSED", close)
ns.On("PLAYER_ENTERING_WORLD", close)
ns.On("PLAYER_LEAVING_WORLD", close)
local function bagChanged()
    if enabled() and panel then
        clearHighlight()
        bagsChanged = true
    end
end
ns.On("BAG_UPDATE", bagChanged)
ns.On("BAG_UPDATE_DELAYED", bagChanged)
