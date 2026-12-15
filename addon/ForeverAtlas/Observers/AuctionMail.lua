local _, ns = ...
local open, ready = false, false
local version = 2
local maxRecords, maxCopper = 100, 9007199254740991
-- The same mail read again may report an expiry that differs by however stale the inbox list is.
local sameMailSeconds = 1800
local logFields = { "records", "returns" }
local kinds = { seller = "sale", buyer = "purchase", seller_temp_invoice = "sale" }

ns.ObserveEvent("auctionMail", "MAIL_SHOW", function() open, ready = true, false end)
ns.ObserveEvent("auctionMail", "MAIL_INBOX_UPDATE", function() if open then ready = true end end)
ns.ObserveEvent("auctionMail", "MAIL_CLOSED", function() open, ready = false, false end)
ns.ObserveEvent("auctionMail", "PLAYER_ENTERING_WORLD", function() open, ready = false, false end)

local function hash(text)
    local value = 5381
    for index = 1, #text do value = (value * 33 + text:byte(index)) % 2147483647 end
    return value
end

-- The third invoice value is the other player's name. It is discarded here and never stored.
local function readInvoice(mail)
    local ok, invoiceType, itemName, _, bid, buyout, deposit, consignment, _, _, _, count = ns.Call(ns.Api(_G, "GetInboxInvoiceInfo"), mail)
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

-- Classic uses one item placeholder in these localized templates. The literals must not act as Lua pattern syntax.
local function subjectPattern(value)
    local template = ns.Plain(value, 256)
    if not template then return end
    local first, last = template:find("%%s")
    if not first then first, last = template:find("%%1%$s") end
    if not first then return end
    local prefix = template:sub(1, first - 1):gsub("(%p)", "%%%1")
    local suffix = template:sub(last + 1):gsub("(%p)", "%%%1")
    if prefix ~= "" or suffix ~= "" then return "^" .. prefix .. ".+" .. suffix .. "$" end
end

local function readReturn(mail, subject, canReply, expired, cancelled)
    -- Player mail can mimic a subject. Require a non-replyable header and a readable attachment name.
    if ns.IsSecret(canReply) or canReply then return end
    subject = ns.Plain(subject, 512)
    if not subject then return end
    local isExpired = expired ~= nil and subject:match(expired) ~= nil
    local isCancelled = cancelled ~= nil and subject:match(cancelled) ~= nil
    if isExpired == isCancelled then return end
    local read, name, _, _, count = ns.Call(ns.Api(_G, "GetInboxItem"), mail, 1)
    name = read and ns.Plain(name, 128)
    if not name then return end
    local link = ns.Read(ns.Api(_G, "GetInboxItemLink"), "string", mail, 1)
    return { kind = isExpired and "expired" or "cancelled", itemName = name, itemId = ns.LinkID(link, "item"),
        quantity = ns.Integer(count, 1) }
end

local function readMail(mail, now, expired, cancelled)
    local ok, _, _, _, subject, _, _, daysLeft, _, _, _, _, canReply = ns.Call(ns.Api(_G, "GetInboxHeaderInfo"), mail)
    daysLeft = ok and ns.Value(daysLeft, "number")
    if not daysLeft or daysLeft <= 0 or daysLeft >= 400 then return end
    return readInvoice(mail) or readReturn(mail, subject, canReply, expired, cancelled), now + math.floor(daysLeft * 86400)
end

local function fingerprint(row)
    return string.format("%s:%x:%d:%d:%d:%d:", row.kind .. (row.pending and "-pending" or ""), hash(row.itemName or ""),
        row.bidCopper or 0, row.buyoutCopper or 0, row.depositCopper or 0, row.feeCopper or 0)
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

local function eachMail(section, visit)
    for _, field in ipairs(logFields) do
        for _, row in ipairs(ns.Value(section[field], "table") or {}) do visit(row) end
    end
end

function ns.RememberClearedInvoices(key, section, now)
    local retained = clearedInvoices(key, now)
    eachMail(section, function(row)
        if canRemember(row, now) then
            retained[#retained + 1] = { id = row.id, expiresAt = row.expiresAt }
        end
    end)
    while #retained > maxRecords do table.remove(retained, 1) end
    if #retained > 0 then
        local settings = ns.db.settings
        settings.clearedAuctionInvoices = ns.Value(settings.clearedAuctionInvoices, "table") or {}
        settings.clearedAuctionInvoices[key] = retained
    end
end

local function save(rows)
    if #rows > maxRecords then
        local order = {}
        for index, row in ipairs(rows) do order[row] = index end
        table.sort(rows, function(a, b)
            local first = ns.Value(a.firstSeenAt, "number") or 0
            local second = ns.Value(b.firstSeenAt, "number") or 0
            return first < second or (first == second and order[a] < order[b])
        end)
    end
    -- Separate lists let older readers keep importing invoices unchanged.
    local records, returns = {}, {}
    for index = math.max(1, #rows - maxRecords + 1), #rows do
        local row = rows[index]
        local target = (row.kind == "expired" or row.kind == "cancelled") and returns or records
        target[#target + 1] = row
    end
    ns.SetSection("auctionMail", { version = version, completeness = "partial", records = records, returns = returns }, "mail")
end

local function capture()
    if not open or not ready or not ns.capabilities.auctionInvoices or not ns.character then return end
    local now = ns.Now()
    local ok, visible = ns.Call(ns.Api(_G, "GetInboxNumItems"))
    visible = ns.Integer(visible, 0)
    if not now or not ok or not visible then return end
    local previous = ns.Value(ns.character.sections.auctionMail, "table")
    if previous and previous.version and previous.version ~= 1 and previous.version ~= version then return end
    local records, used, claimed = {}, {}, {}
    eachMail(previous or {}, function(row)
        if type(row) == "table" and type(row.id) == "string" and type(row.expiresAt) == "number" then
            records[#records + 1] = row
            used[row.id] = true
        end
    end)
    -- Suppress recently cleared mail still visible in the inbox without re-exporting its records.
    local known, cleared = #records, clearedInvoices(ns.characterKey, now)
    for _, row in ipairs(cleared) do used[row.id] = true end
    local expired = subjectPattern(AUCTION_EXPIRED_MAIL_SUBJECT)
    local cancelled = subjectPattern(AUCTION_REMOVED_MAIL_SUBJECT)
    for mail = 1, math.min(visible, maxRecords) do
        local row, expiresAt = readMail(mail, now, expired, cancelled)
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
    save(records)
end

ns.Capability("auctionInvoices", function()
    return ns.Api(_G, "GetInboxHeaderInfo") and ns.Api(_G, "GetInboxNumItems")
        and (ns.Api(_G, "GetInboxInvoiceInfo") or (ns.Api(_G, "GetInboxItem")
            and (subjectPattern(AUCTION_EXPIRED_MAIL_SUBJECT) or subjectPattern(AUCTION_REMOVED_MAIL_SUBJECT))))
end)
ns.ObserveAs("auctionMail", "mail", capture, "MAIL_INBOX_UPDATE")
ns.GateScan("auctionMail", function() return open and ready end, "MAIL_CLOSED", "PLAYER_ENTERING_WORLD")
