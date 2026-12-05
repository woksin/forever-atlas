local _, ns = ...
local maximumRecords, maximumAttachments, confirmationSeconds = 64, 24, 5
local hooked = {}
local open, ready, claim, attempt

local function signature(copper, items, except)
    local totals, parts = {}, {}
    for slot, item in pairs(items) do
        if slot ~= except then totals[item.itemId] = (totals[item.itemId] or 0) + item.quantity end
    end
    for id, quantity in pairs(totals) do parts[#parts + 1] = id .. ":" .. quantity end
    table.sort(parts)
    if copper > 0 or #parts > 0 then return copper .. "/" .. table.concat(parts, ",") end
end

local function readAttachments(index, maximum, expected)
    local items, count = {}, 0
    for slot = 1, maximum do
        local ok, name, id, _, quantity = ns.Call(GetInboxItem, index, slot)
        if not ok or ns.IsSecret(name) or ns.IsSecret(id) or ns.IsSecret(quantity) then return end
        if name ~= nil or id ~= nil or (quantity ~= nil and quantity ~= 0) then
            id = ns.Integer(id, 1) or ns.LinkID(ns.Read(GetInboxItemLink, "string", index, slot), "item")
            quantity = ns.Integer(quantity, 1)
            if not id or not quantity then return end
            items[slot], count = { itemId = id, quantity = quantity }, count + 1
        end
    end
    if count == expected then return items end
end

local function inbox()
    local ok, shown, total = ns.Call(GetInboxNumItems)
    shown, total = ns.Integer(shown, 0, 100), ns.Integer(total, 0, 100)
    local maximum = ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, maximumAttachments)
    if not ok or not shown or total ~= shown or not maximum then return end
    local rows, counts = {}, {}
    for index = 1, shown do
        local read, _, _, sender, _, copper, cod, _, count, _, returned = ns.Call(GetInboxHeaderInfo, index)
        if not read or ns.IsSecret(sender) then return end
        local own = ns.OwnMailCharacter(sender)
        if own then
            if ns.IsSecret(count) or ns.IsSecret(returned) then return end
            copper, cod, count = ns.Integer(copper, 0), ns.Integer(cod, 0), count == nil and 0 or ns.Integer(count, 0, maximum)
            if not copper or not cod or not count then return end
            if cod == 0 and not returned then
                local items = readAttachments(index, maximum, count)
                if not items then return end
                local key = signature(copper, items)
                if key then
                    rows[index] = { sender = own, copper = copper, items = items, signature = key }
                    counts[own] = counts[own] or {}
                    counts[own][key] = (counts[own][key] or 0) + 1
                end
            end
        end
    end
    return rows, counts
end

local function pending(sender, recipient, key, now)
    local character = ns.db.characters[sender]
    local outgoing = character and character.sections.outgoingMail
    local match
    for _, record in ipairs(outgoing and outgoing.records or {}) do
        if record.transferPending and record.recipientKey == recipient and record.codCopper == 0
            and record.sentAt < now and record.sentAt >= ns.OutgoingMailCutoff(now)
            and signature(record.moneyCopper, record.items) == key then
            if match then return end
            match = record
        end
    end
    return match
end

local function take(kind, index, slot)
    if attempt then attempt, claim = nil, nil; return end -- No concurrent pickup can prove which request succeeded.
    if not open or not ready or not ns.Enabled("outgoingMail") then return end
    local recipient, now = ns.LiveCharacterKey(), ns.Now()
    if not recipient or not ns.db.knownCharacters[recipient] or not now then return end
    -- The secure hook runs after the request, while the old inbox reading is still present. If the
    -- client has already changed the row, it cannot match a pending send (or an exact residual).
    local rows, counts = inbox()
    local row = rows and rows[ns.Integer(index, 1, 100)]
    if not row or row.sender == recipient or counts[row.sender][row.signature] ~= 1 then claim = nil; return end
    local record = claim and claim.sender == row.sender and claim.remaining == row.signature and claim.record
        or pending(row.sender, recipient, row.signature, now)
    claim = nil
    if not record or record.sentAt < ns.OutgoingMailCutoff(now) then return end
    local remaining
    if kind == "item" then
        slot = ns.Integer(slot, 1, maximumAttachments)
        if not slot or not row.items[slot] then return end
        remaining = signature(row.copper, row.items, slot)
    elseif kind == "money" then
        if row.copper == 0 then return end
        remaining = signature(0, row.items)
    end
    local expected = counts[row.sender]
    expected[row.signature] = nil
    if remaining then
        if expected[remaining] then return end -- A pre-existing identical residual cannot be tracked.
        expected[remaining] = 1
    end
    attempt = { sender = row.sender, recipient = recipient, record = record, remaining = remaining, expected = expected, at = now }
end

local function completed(receipt, now)
    local record = receipt.record
    local sections = ns.character.sections
    local records, stored = {}, sections.ownMailTransfers and sections.ownMailTransfers.records or {}
    for i = math.max(1, #stored - maximumRecords + 2), #stored do records[#records + 1] = stored[i] end
    local items = {}
    for i, item in ipairs(record.items) do items[i] = { itemId = item.itemId, quantity = item.quantity } end
    local evidence = { recordId = record.recordId, senderKey = receipt.sender, sentAt = record.sentAt,
        completedAt = now, moneyCopper = record.moneyCopper, items = items }
    records[#records + 1] = evidence
    local section = { version = 1, completeness = "partial", records = records }
    ns.SetSection("ownMailTransfers", section, "outgoingMail", now)
    if sections.ownMailTransfers ~= section then return end -- Retain pending if the storage budget rejected the receipt.
    record.transferPending = nil
    local outgoing = ns.db.characters[receipt.sender].sections.outgoingMail
    ns.ShrinkStoredSection(receipt.sender, "outgoingMail", outgoing)
end

local function inboxUpdated()
    if not open then return end
    ready = true
    local receipt = attempt
    attempt = nil
    if not receipt and not claim then return end
    if not ns.Enabled("outgoingMail") then claim = nil; return end
    local _, counts = inbox()
    if not receipt then
        local rows = counts and counts[claim.sender]
        if not rows or rows[claim.remaining] ~= 1 then claim = nil end
        return
    end
    local now = ns.Now()
    if not counts or not now or now < receipt.at or now > receipt.at + confirmationSeconds
        or receipt.record.sentAt < ns.OutgoingMailCutoff(now) or receipt.recipient ~= ns.LiveCharacterKey() then return end
    local observed = counts[receipt.sender] or {}
    for key, count in pairs(receipt.expected) do if observed[key] ~= count then return end end
    for key, count in pairs(observed) do if receipt.expected[key] ~= count then return end end
    if receipt.remaining then claim = receipt else completed(receipt, now) end
end

local function reset()
    open, ready, claim, attempt = false, false, nil, nil
end

local function hook(name, callback, required)
    if not hooked[name] then hooked[name] = ns.Call(hooksecurefunc, name, callback) end
    return hooked[name] or not required
end

ns.ObserveEvent("outgoingMail", "MAIL_SHOW", function()
    reset()
    if not ns.Enabled("outgoingMail") or not ns.Value(hooksecurefunc, "function") then return end
    -- A return or delete is not a pickup, even when it removes exactly the expected attachments.
    local function abandon() claim, attempt = nil, nil end
    if not hook("ReturnInboxItem", abandon, true) or not hook("DeleteInboxItem", abandon, true) then return end
    for name, kind in pairs({ TakeInboxItem = "item", TakeInboxMoney = "money", AutoLootMailItem = "all" }) do
        if ns.Value(_G[name], "function") then
            local action = kind
            hook(name, function(index, slot) ns.RunObserver("outgoingMail", take, action, index, slot) end)
        end
    end
    open = true
end)
ns.ObserveEvent("outgoingMail", "MAIL_INBOX_UPDATE", inboxUpdated)
ns.ObserveEvent("outgoingMail", "MAIL_FAILED", function() claim, attempt = nil, nil end)
ns.ObserveEvent("outgoingMail", "MAIL_CLOSED", reset)
ns.ObserveEvent("outgoingMail", "PLAYER_ENTERING_WORLD", reset)
