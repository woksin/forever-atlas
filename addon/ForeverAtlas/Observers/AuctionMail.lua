local _, ns = ...
local open, ready = false, false
local maxRecords, maxCopper = 100, 9007199254740991
-- The same mail read again may report an expiry that differs by however stale the inbox list is.
local sameMailSeconds = 1800
local kinds = { seller = "sale", buyer = "purchase", seller_temp_invoice = "sale" }

ns.On("MAIL_SHOW", function() open, ready = true, false end)
ns.On("MAIL_INBOX_UPDATE", function() if open then ready = true end end)
ns.On("MAIL_CLOSED", function() open, ready = false, false end)
ns.On("PLAYER_ENTERING_WORLD", function() open, ready = false, false end)

local function hash(text)
    local value = 5381
    for index = 1, #text do value = (value * 33 + text:byte(index)) % 2147483647 end
    return value
end

-- The third invoice value is the other player's name. It is discarded here and never stored.
local function readInvoice(mail)
    local ok, invoiceType, itemName, _, bid, buyout, deposit, consignment, _, _, _, count = ns.Call(GetInboxInvoiceInfo, mail)
    invoiceType = ok and ns.Value(invoiceType, "string")
    local kind = invoiceType and kinds[invoiceType]
    bid = ns.Integer(bid, 1, maxCopper)
    if not kind or not bid then return end
    local row = { kind = kind, itemName = ns.Plain(itemName, 128), bidCopper = bid,
        buyoutCopper = ns.Integer(buyout, 1, maxCopper), quantity = ns.Integer(count, 1) }
    if kind == "sale" then
        row.depositCopper, row.feeCopper = ns.Integer(deposit, 0, maxCopper), ns.Integer(consignment, 0, maxCopper)
        if not row.depositCopper or not row.feeCopper then return end
        if invoiceType == "seller_temp_invoice" then row.pending = true end
    else
        local read, _, id = ns.Call(GetInboxItem, mail, 1)
        row.itemId = read and ns.Integer(id, 1) or ns.LinkID(ns.Read(GetInboxItemLink, "string", mail, 1), "item")
    end
    return row
end

local function expiry(mail, now)
    local ok, _, _, _, _, _, _, daysLeft = ns.Call(GetInboxHeaderInfo, mail)
    daysLeft = ok and ns.Value(daysLeft, "number")
    if daysLeft and daysLeft > 0 and daysLeft < 400 then return now + math.floor(daysLeft * 86400) end
end

local function fingerprint(row)
    return string.format("%s:%x:%d:%d:%d:%d:", row.kind .. (row.pending and "-pending" or ""), hash(row.itemName or ""),
        row.bidCopper, row.buyoutCopper or 0, row.depositCopper or 0, row.feeCopper or 0)
end

function ns.InvoiceExpired(expiresAt, now)
    return ns.ObservationIsOlder(expiresAt, now - sameMailSeconds)
end

local function canRemember(row, now)
    return type(row) == "table" and ns.Plain(row.id, 128) and ns.Integer(row.expiresAt, 1, 253402300799)
        and not ns.InvoiceExpired(row.expiresAt, now)
end

local function clearedInvoices(key, now)
    local byCharacter = ns.Value(ns.db.settings.clearedAuctionInvoices, "table")
    local old = byCharacter and ns.Value(byCharacter[key], "table")
    local retained = {}
    if not old then return retained end
    for i = math.max(1, #old - maxRecords + 1), #old do
        if canRemember(old[i], now) then retained[#retained + 1] = old[i] end
    end
    if #retained ~= #old then
        byCharacter[key] = #retained > 0 and retained or nil
        ns.Touch()
    end
    return retained
end

function ns.RememberClearedInvoices(key, section, now)
    local retained = clearedInvoices(key, now)
    for _, row in ipairs(ns.Value(section.records, "table") or {}) do
        if canRemember(row, now) then
            retained[#retained + 1] = { id = row.id, expiresAt = row.expiresAt }
        end
    end
    while #retained > maxRecords do table.remove(retained, 1) end
    if #retained > 0 then
        local settings = ns.db.settings
        settings.clearedAuctionInvoices = ns.Value(settings.clearedAuctionInvoices, "table") or {}
        settings.clearedAuctionInvoices[key] = retained
    end
end

local function capture()
    if not open or not ready or not ns.capabilities.auctionInvoices or not ns.character then return end
    local now = ns.Now()
    local ok, visible = ns.Call(GetInboxNumItems)
    visible = ns.Integer(visible, 0)
    if not now or not ok or not visible then return end
    local previous = ns.Value(ns.character.sections.auctionMail, "table")
    local records, used, claimed = {}, {}, {}
    for _, row in ipairs(previous and ns.Value(previous.records, "table") or {}) do
        if type(row) == "table" and type(row.id) == "string" and type(row.expiresAt) == "number" then
            records[#records + 1] = row
            used[row.id] = true
        end
    end
    -- Suppress recently cleared invoices still visible in the inbox without re-exporting their records.
    local known, cleared = #records, clearedInvoices(ns.characterKey, now)
    for _, row in ipairs(cleared) do used[row.id] = true end
    for mail = 1, math.min(visible, 100) do
        local row, expiresAt = readInvoice(mail), expiry(mail, now)
        if row and expiresAt then
            local prefix, seen = fingerprint(row), false
            for index = 1, known + #cleared do
                local old = index <= known and records[index] or cleared[index - known]
                if not claimed[index] and old.id:sub(1, #prefix) == prefix and math.abs(old.expiresAt - expiresAt) <= sameMailSeconds then
                    claimed[index], seen = true, true
                    break
                end
            end
            if not seen then
                -- Identical mails read together get increasing ordinals; an ordinal freed by a collected mail maps to a known id.
                local ordinal, id = 0, nil
                repeat
                    ordinal = ordinal + 1
                    id = string.format("%s%d:%d", prefix, math.floor(expiresAt / 3600), ordinal)
                until not used[id]
                row.id, row.firstSeenAt, row.expiresAt = id, now, expiresAt
                used[id] = true
                records[#records + 1] = row
            end
        end
    end
    while #records > maxRecords do table.remove(records, 1) end
    -- A log of invoices seen so far, not the inbox contents: collected mail stays, unread or skipped mail is absent.
    ns.SetSection("auctionMail", { completeness = "partial", records = records }, "mail")
end

ns.Capability("auctionInvoices", function()
    return type(GetInboxInvoiceInfo) == "function" and type(GetInboxHeaderInfo) == "function" and type(GetInboxNumItems) == "function"
end)
ns.Observe("mail", capture, "MAIL_INBOX_UPDATE")
