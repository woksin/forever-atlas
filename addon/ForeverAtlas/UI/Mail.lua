local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read, label = slots.Call, slots.Read, slots.Label
local width, pageSize = 392, 4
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
    local item = matchingSlot(readBags(), row)
    if item then highlighted = slots.Highlight(panel.overlay, item) end
    local notice = item and string.format(L.mailSlotManual, item.bag, item.slot) or L.mailSlotUnavailable
    call(panel.notice, "SetText", highlighted and "" or notice)
    if row.status == "ready" and panel.recipient then
        panel.recipient.value = row.destination
        if call(panel.recipient, "SetText", row.destination) then
            call(panel.copy, "Show")
            call(panel.recipient, "Show")
        end
    end
end

local function makeRow(frame, index)
    local row = ns.Read(CreateFrame, "table", "Button", nil, frame)
    if not row then return end
    call(row, "SetPoint", "TOPLEFT", frame, "TOPLEFT", 8, -51 - (index - 1) * 51)
    call(row, "SetSize", width - 16, 48)
    call(row, "SetHighlightTexture", "Interface\\Buttons\\UI-Listbox-Highlight2", "ADD")
    row.title = label(row, "GameFontNormal", 5, -3, false)
    row.detail = label(row, "GameFontHighlightSmall", 5, -18, false)
    row.bags = label(row, "GameFontHighlightSmall", 5, -32, false)
    if not (row.title and row.detail and row.bags and slots.Paint(row, 0.16, 0.19, 0.22, 1)) then return end
    call(row, "SetScript", "OnClick", function() if row.item then selectRow(row.item) end end)
    return row
end

local function editBox(frame)
    local edit = ns.Read(CreateFrame, "table", "EditBox", nil, frame, "InputBoxTemplate")
    if not edit then return end
    call(edit, "Hide")
    if not call(edit, "SetAutoFocus", false) then return end
    call(edit, "SetSize", 239, 22)
    call(edit, "SetPoint", "TOPRIGHT", frame, "TOPRIGHT", -11, -285)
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
    call(frame, "SetSize", width, 338)
    call(frame, "SetClampedToScreen", true)
    call(frame, "SetFrameStrata", "DIALOG")
    if not slots.Paint(frame, 0.08, 0.11, 0.14, 0.98) then return end
    local title = label(frame, "GameFontNormal", 10, -9, false)
    local intro = label(frame, "GameFontHighlightSmall", 10, -27, true)
    frame.notice = label(frame, "GameFontHighlightSmall", 10, -259, true)
    if not (title and intro and frame.notice) then return end
    call(title, "SetText", L.mail)
    call(intro, "SetText", L.mailIntro)
    frame.rows = {}
    for i = 1, pageSize do
        frame.rows[i] = makeRow(frame, i)
        if not frame.rows[i] then return end
    end
    frame.previous = pageButton(frame, "BOTTOMLEFT", 8, L.mailPrevious, -1)
    frame.next = pageButton(frame, "BOTTOMRIGHT", -8, L.mailNext, 1)
    if not (frame.previous and frame.next) then return end
    frame.overlay = slots.HighlightOverlay(frame)
    frame.recipient = editBox(frame)
    if frame.recipient then
        frame.copy = label(frame, "GameFontHighlightSmall", 10, -289, false)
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

local function render(row, item, counts, complete)
    row.item = item
    if not item then call(row, "Hide"); return end
    local count = counts and (counts[item.itemId] or 0)
    local live = count and string.format(complete and L.mailBagCount or L.mailBagPartial, count) or L.mailBagUnknown
    call(row.title, "SetText", item.name)
    call(row.detail, "SetText", string.format(L.mailRow, item.quantity, item.destination, L.mailStatuses[item.status]))
    call(row.bags, "SetText", live)
    call(row, "Show")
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
    for i, row in ipairs(panel.rows) do render(row, items[(page - 1) * pageSize + i], counts, complete) end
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
