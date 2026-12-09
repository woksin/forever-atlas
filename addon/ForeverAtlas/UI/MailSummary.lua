local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call = slots.Call
local panel, open, ready
local maxVisible, soonDays = 100, 3

local function attachmentCount(index, count)
    local maxAttachments = ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24)
    local slots = ns.Integer(count, 0, maxAttachments or 24)
    if slots then return slots end
    if not maxAttachments or not ns.Value(GetInboxItem, "function") then return end
    slots = 0
    for slot = 1, maxAttachments do
        local ok, name, id, _, quantity = ns.Call(GetInboxItem, index, slot)
        if not ok or ns.IsSecret(name) or ns.IsSecret(id) or ns.IsSecret(quantity) then return end
        if name ~= nil or id ~= nil or (quantity ~= nil and quantity ~= 0) then slots = slots + 1 end
    end
    return slots
end

local function summarize()
    local ok, visible, total = ns.Call(GetInboxNumItems)
    visible, total = ns.Integer(visible, 0), ns.Integer(total, 0)
    if not ok or not visible then return end
    local data = { copper = 0, attachments = 0, charged = 0, rows = {}, expiring = {},
        partial = total ~= visible or visible > maxVisible }
    for index = 1, math.min(visible, maxVisible) do
        -- Ignore sender, subject and body; the number shown is the current inbox position.
        local read, _, _, _, _, copper, cod, days, count = ns.Call(GetInboxHeaderInfo, index)
        copper, cod = ns.Integer(copper, -2147483647), ns.Integer(cod, -2147483647)
        if not read then
            data.partial = true
        else
            if (cod and cod ~= 0) or (copper and copper < 0) then
                data.charged = data.charged + 1
                if #data.rows < 5 then data.rows[#data.rows + 1] = tostring(index) end
            elseif copper and cod == 0 then
                data.copper = data.copper + copper
                count = attachmentCount(index, count)
                if count then data.attachments = data.attachments + count else data.partial = true end
            else
                data.partial = true
            end
            days = ns.Value(days, "number")
            if not days or not (days >= 0 and days <= 400) then data.partial = true
            elseif days <= soonDays then
                data.expiring[#data.expiring + 1] = { index = index, days = days }
            end
        end
    end
    return data
end

local function lines()
    if not ns.Value(GetInboxNumItems, "function") or not ns.Value(GetInboxHeaderInfo, "function") then
        return L.qolUnavailable
    end
    if not ready then return L.mailSummaryLoading end
    local data = summarize()
    if not data then return L.mailSummaryUnknown end
    local text = { string.format(L.mailSummaryTotals, ns.Copper(data.copper), data.attachments) }
    if data.charged > 0 then
        local rows = table.concat(data.rows, ", ")
        if data.charged > #data.rows then rows = rows .. L.mailSummaryMoreRows end
        text[#text + 1] = string.format(L.mailSummaryCharged, data.charged, rows)
    else
        text[#text + 1] = L.mailSummaryNoCharged
    end
    if #data.expiring > 0 then
        table.sort(data.expiring, function(a, b)
            if a.days ~= b.days then return a.days < b.days end
            return a.index < b.index
        end)
        local details = {}
        for i = 1, math.min(3, #data.expiring) do
            local row = data.expiring[i]
            local days = row.days < 1 and L.mailSummaryLessThanDay or string.format(L.mailSummaryDays, math.floor(row.days))
            details[i] = string.format(L.mailSummaryExpiryRow, row.index, days)
        end
        local rows = table.concat(details, ", ")
        if #data.expiring > #details then rows = rows .. L.mailSummaryMoreRows end
        text[#text + 1] = string.format(L.mailSummaryExpiring, #data.expiring, rows)
    else
        text[#text + 1] = L.mailSummaryNoExpiring
    end
    if data.partial then text[#text + 1] = L.mailSummaryPartial end
    text[#text + 1] = L.mailSummaryManual
    return table.concat(text, "\n")
end

local function build(mailbox, inbox)
    local frame = ns.QolPanel(mailbox, inbox, 4, 362, 130, L.mailSummaryTitle)
    if not frame then return end
    frame.status = slots.Label(frame, "GameFontHighlightSmall", 8, -29, true)
    if frame.status then return frame end
end

function ns.RefreshMailSummary()
    local mailbox = open and ns.QolEnabled("mailSummary") and ns.Value(MailFrame, "table")
    local inbox = mailbox and ns.Value(InboxFrame, "table")
    if not inbox then call(panel, "Hide"); return end
    panel = panel or build(mailbox, inbox)
    if not panel then return end
    call(panel.status, "SetText", lines())
    call(panel, "Show")
end

local function close()
    open, ready = false, false
    ns.RefreshMailSummary()
end

ns.On("MAIL_SHOW", function()
    if open then return end
    open = true
    ns.RefreshMailSummary()
    if not panel and ns.QolEnabled("mailSummary") then ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshMailSummary) end
end)
ns.On("MAIL_INBOX_UPDATE", function()
    if open then ready = true; ns.RefreshMailSummary() end
end)
ns.On("MAIL_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("ADDON_LOADED", function() if open then ns.RefreshMailSummary() end end)
