local _, ns = ...
local open, ready = false, false

ns.ObserveEvent("mail", "MAIL_SHOW", function() open, ready = true, false end)
ns.ObserveEvent("mail", "MAIL_INBOX_UPDATE", function() if open then ready = true end end)
ns.ObserveEvent("mail", "MAIL_CLOSED", function() open, ready = false, false end)
ns.ObserveEvent("mail", "PLAYER_ENTERING_WORLD", function() open, ready = false, false end)

-- Expiry evidence for one inbox row. Only the remaining days, attached money and cash-on-delivery are read; the
-- sender and subject returned by the same call are never kept. Anything unreadable is left out, not guessed.
local function header(api, mail, attachments, now)
    local ok, _, _, _, _, money, cod, daysLeft = ns.Call(api, mail)
    if not ok then return nil, false end
    money, cod, daysLeft = ns.Integer(money, 0, 2147483647), ns.Integer(cod, 0, 2147483647), ns.Value(daysLeft, "number")
    -- The Classic header positions are unverified on Forever. Never treat a COD charge as incoming money.
    local moneyKnown = money ~= nil and cod ~= nil and (cod == 0 or money == 0)
    if attachments == 0 and (money or 0) == 0 then return nil, moneyKnown end
    local row = { attachments = attachments, attachedMoneyCopper = moneyKnown and money or nil }
    if now and daysLeft and daysLeft > 0 and daysLeft < 400 then row.expiresAt = math.floor((now + daysLeft * 86400) / 60) * 60 end
    if money and money > 0 then row.moneyCopper = money end -- Legacy expiry readers still need to detect money-only rows.
    if cod and cod > 0 then row.cod, row.codCopper = true, cod end
    return row, moneyKnown
end

local function capture()
    if not open or not ready or not ns.capabilities.mail then return end
    local ok, visible, total = ns.Call(GetInboxNumItems)
    visible, total = ns.Integer(visible, 0), ns.Integer(total, 0)
    if not ok or not visible then return end
    local maxAttachments = ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24)
    if not maxAttachments then return end
    local headerApi = ns.Value(GetInboxHeaderInfo, "function")
    local items, mails, complete = {}, {}, total == visible and visible <= 100
    local moneyComplete = complete
    local now = ns.Now()
    for mail = 1, math.min(visible, 100) do
        local attached = 0
        for slot = 1, maxAttachments do
            local read, name, id, _, count = ns.Call(GetInboxItem, mail, slot)
            if not read or ns.IsSecret(name) or ns.IsSecret(id) or ns.IsSecret(count) then
                complete = false
            elseif name ~= nil or id ~= nil or (count ~= nil and count ~= 0) then
                local itemId = ns.Integer(id, 1) or ns.LinkID(ns.Read(GetInboxItemLink, "string", mail, slot), "item")
                local quantity = ns.Integer(count, 1)
                attached = attached + 1
                if itemId and quantity and #items < 256 then
                    items[#items + 1] = { itemId = itemId, quantity = quantity, location = string.format("mail:%d:%d", mail, slot) }
                else
                    complete = false
                end
            end
        end
        if headerApi then
            local row, moneyKnown = header(headerApi, mail, attached, now)
            moneyComplete = moneyComplete and moneyKnown
            if row then mails[#mails + 1] = row end
        end
    end
    ns.SetSection("mail", { completeness = complete and "complete" or "partial", items = items,
        mails = headerApi and mails or nil, attachedMoneyComplete = headerApi and moneyComplete })
end

ns.Capability("mail", function() return type(GetInboxNumItems) == "function" and type(GetInboxItem) == "function" end)
ns.Observe("mail", capture, "MAIL_INBOX_UPDATE")
ns.GateScan("mail", function() return open and ready end, "MAIL_CLOSED", "PLAYER_ENTERING_WORLD")
