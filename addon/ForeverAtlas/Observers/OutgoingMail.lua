local _, ns = ...
local version, maximumRecords, maximumAttachments = 1, 64, 12
local buttonHooked, sendHooked, candidate, pending

function ns.OutgoingMailCutoff(now) return now - 30 * 86400 end

local function attachments()
    local count = ns.Integer(ATTACHMENTS_MAX_SEND, 1, maximumAttachments)
    if not count then return end
    local items = {}
    for slot = 1, count do
        local present = ns.Read(HasSendMailItem, "boolean", slot)
        if present == nil then return end
        if present then
            local ok, _, id, _, quantity = ns.Call(GetSendMailItem, slot)
            if not ok then return end
            id = ns.Integer(id, 1) or ns.LinkID(ns.Read(GetSendMailItemLink, "string", slot), "item")
            quantity = ns.Integer(quantity, 1)
            if not id or not quantity then return end
            items[#items + 1] = { itemId = id, quantity = quantity }
        end
    end
    return items
end

local function recipient()
    local box = SendMailNameEditBox
    local raw = box and ns.Plain(ns.Read(box.GetText, "string", box), 193)
    if not raw then return end
    local name, realm = raw:match("^%s*([^%s%-]+)%s*%-%s*(.-)%s*$")
    if name then
        realm = ns.Plain(realm, 128)
        if realm then return ns.Plain(name, 64), realm end
        return
    end
    name = raw:match("^%s*([^%s%-]+)%s*$")
    return ns.Plain(name, 64), ns.Plain(ns.Read(GetNormalizedRealmName, "string"), 128)
        or ns.Plain(ns.Read(GetRealmName, "string"), 128)
end

local function draft()
    if not ns.character or not ns.Enabled("outgoingMail") then return end
    local name, realm = recipient()
    local items = attachments()
    local copper = ns.Integer(ns.Read(MoneyInputFrame_GetCopper, "number", SendMailMoney), 0)
    local moneyButton = SendMailSendMoneyButton
    if not moneyButton then return end
    local ok, checked = ns.Call(moneyButton.GetChecked, moneyButton)
    if not ok or ns.IsSecret(checked) or not name or not items or not copper then return end
    local sendingMoney = not not checked -- Same branch as the Classic send-button handler.
    if #items == 0 and (not sendingMoney or copper == 0) then return end -- No inventory or currency evidence.
    return { recipientName = name, recipientRealm = realm, items = items,
        moneyCopper = sendingMoney and copper or 0, codCopper = sendingMoney and 0 or copper }
end

local function store()
    local record = pending
    pending = nil
    if not record or not ns.character or not ns.Enabled("outgoingMail") then return end
    local now = ns.Now()
    if not now then return end
    local old = ns.character.sections.outgoingMail
    if old and (type(old) ~= "table" or old.version ~= version or type(old.records) ~= "table") then return end
    local records, stored = {}, old and old.records or {}
    for i = math.max(1, #stored - maximumRecords + 2), #stored do
        local row = stored[i]
        if type(row) == "table" and ns.Integer(row.sentAt, 1, 253402300799) and row.sentAt >= ns.OutgoingMailCutoff(now) and row.sentAt <= now then
            records[#records + 1] = row
        end
    end
    record.sentAt, record.recordId = now, ns.RandomToken("sent", now)
    records[#records + 1] = record
    ns.SetSection("outgoingMail", { version = version, completeness = "partial", records = records })
    ns.QueueCategory("bags")
end

local function available()
    return ns.Value(hooksecurefunc, "function") and ns.Value(SendMail, "function")
        and ns.Value(HasSendMailItem, "function") and ns.Value(GetSendMailItem, "function")
        and ns.Value(MoneyInputFrame_GetCopper, "function") and ns.Integer(ATTACHMENTS_MAX_SEND, 1, maximumAttachments)
end

ns.Capability("outgoingMail", available)
ns.ObserveEvent("outgoingMail", "MAIL_SHOW", function()
    candidate, pending = nil, nil
    local button = SendMailMailButton
    if not button or not available() then return end
    if not sendHooked then
        sendHooked = ns.Call(hooksecurefunc, "SendMail", function()
            pending, candidate = candidate, nil
        end)
    end
    if sendHooked and not buttonHooked then
        -- The compose controls still hold the attachments in PreClick. Do not replace the handler.
        buttonHooked = ns.Call(button.HookScript, button, "PreClick", function()
            candidate = nil
            local ok, snapshot = ns.RunObserver("outgoingMail", draft)
            if ok then candidate = snapshot end
        end)
        ns.Call(button.HookScript, button, "PostClick", function() candidate = nil end)
    end
end)
ns.ObserveEvent("outgoingMail", "MAIL_SEND_SUCCESS", store)
for _, event in ipairs({ "MAIL_FAILED", "MAIL_CLOSED", "PLAYER_ENTERING_WORLD" }) do
    ns.ObserveEvent("outgoingMail", event, function() candidate, pending = nil, nil end)
end
