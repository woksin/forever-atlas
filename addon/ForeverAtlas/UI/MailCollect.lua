local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read = slots.Call, slots.Read
local feature = "mailCollect"
local bar, job, status
local open, ready, uncertain = false, false, false

local function freeSlotsAPI()
    return ns.Api(C_Container, "GetContainerNumFreeSlots", GetContainerNumFreeSlots)
end

local function available()
    return ns.Value(GetInboxNumItems, "function") and ns.Value(GetInboxHeaderInfo, "function")
        and ns.Value(GetInboxItem, "function") and ns.Value(TakeInboxMoney, "function")
        and ns.Value(TakeInboxItem, "function") and freeSlotsAPI() and ns.Api(C_Timer, "After")
        and ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24)
end

local function generalBagSpace()
    local backpack = ns.BagIndex("Backpack", BACKPACK_CONTAINER)
    local equipped = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS, 0, 12) or ns.Integer(NUM_BAG_SLOTS, 0, 12)
    local api = freeSlotsAPI()
    if not backpack or not equipped or not api then return end
    local unknown
    for bag = backpack, equipped do
        local ok, free, family = ns.Call(api, bag)
        free, family = ns.Integer(free, 0), ns.Integer(family, 0)
        if ok and free and family == 0 and free > 0 then return true end
        if not ok or not free or (free > 0 and not family) then unknown = true end
    end
    if not unknown then return false end
end

local function inboxSize()
    local ok, visible, total = ns.Call(GetInboxNumItems)
    if ok then return ns.Integer(visible, 0, 100), ns.Integer(total, 0) end
end

local function header(index)
    local ok, _, _, _, _, money, cod, _, count = ns.Call(GetInboxHeaderInfo, index)
    if not ok or ns.IsSecret(count) then return end
    -- A debit or any nonzero COD amount makes the whole message ineligible.
    money, cod = ns.Integer(money, -2147483647), ns.Integer(cod, -2147483647)
    count = ns.Integer(count == nil and 0 or count, 0, ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24) or 0)
    if money and cod and count then return money, cod, count end
end

local function attachment(index, slot)
    local ok, name, id, _, quantity = ns.Call(GetInboxItem, index, slot)
    if not ok or ns.IsSecret(name) or ns.IsSecret(id) or ns.IsSecret(quantity) then return end
    if name == nil and id == nil and (quantity == nil or quantity == 0) then return false end
    if ns.Value(name, "string") and ns.Integer(quantity, 1) then return true end
end

local function updateBar()
    local message = status or (not available() and L.qolUnavailable) or (not ready and L.mailCollectLoading) or L.mailCollectIntro
    if job then message = string.format(L.mailCollectProgress, job.collected) end
    call(bar and bar.status, "SetText", message)
    call(bar and bar.action, "SetText", job and L.qolStop or L.mailCollectButton)
    call(bar and bar.action, "SetEnabled", job ~= nil or (not not available() and ready and not uncertain))
end

local function stop(reason)
    if job then
        if job.pending then uncertain, reason = true, L.mailCollectTimeout end
        status = string.format(L.mailCollectResult, job.collected, reason)
    end
    job = nil
    updateBar()
end

local function active()
    return open and ns.QolEnabled(feature) and not ns.InCombat() and read(bar, "IsVisible", "boolean") == true
end

local function nextAction()
    local visible, total = inboxSize()
    if not visible then return nil, L.mailCollectUnknown end
    local skipped = 0
    -- Re-scan from the bottom each time: the client can remove an emptied row and shift indices.
    for index = visible, 1, -1 do
        local money, cod, count = header(index)
        if not money then return nil, L.mailCollectUnknown end
        if cod ~= 0 or money < 0 then
            skipped = skipped + 1
        elseif money > 0 then
            return { index = index, money = money, count = count, visible = visible, total = total }
        elseif count > 0 then
            for slot = 1, ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24) or 0 do
                local occupied = attachment(index, slot)
                if occupied == nil then break end
                if occupied then return { index = index, slot = slot, money = 0, count = count, visible = visible, total = total } end
            end
            return nil, L.mailCollectUnknown
        end
    end
    local outcome = total and total > visible and L.mailCollectLoadedOnly or L.mailCollectDone
    return nil, string.format(outcome, skipped)
end

local function advance()
    local run = job
    if not active() then stop(L.qolStopped); return end
    if not available() then stop(L.qolUnavailable); return end
    local action, reason = nextAction()
    if not action then stop(reason); return end
    if action.slot then
        local space = generalBagSpace()
        if not space then stop(space == false and L.mailCollectBagsFull or L.mailCollectBagUnknown); return end
    end
    local timer = ns.Api(C_Timer, "After")
    run.pending = action
    if not ns.Call(timer, 5, function()
        if job == run and run.pending == action then stop(L.mailCollectTimeout) end
    end) then stop(L.qolUnavailable); return end
    local ok
    if action.slot then ok = ns.Call(TakeInboxItem, action.index, action.slot)
    else ok = ns.Call(TakeInboxMoney, action.index) end
    if not ok then stop(L.mailCollectTimeout) end
end

local function acknowledged(action)
    local visible, total = inboxSize()
    local emptied = action.slot and action.count == 1 or (not action.slot and action.count == 0)
    if emptied and action.total and total and total == action.total - 1
        and (visible == action.visible or visible == action.visible - 1) then return true end
    if visible ~= action.visible or total ~= action.total then return false end
    local money, cod, count = header(action.index)
    if cod ~= 0 then return false end
    if action.slot then
        return money == action.money and count == action.count - 1 and attachment(action.index, action.slot) == false
    end
    return money == 0 and count == action.count
end

local function inboxUpdate()
    if not open then return end
    ready = true
    local run = job
    if not run or not run.pending then ns.RefreshMailCollect(); return end
    if not active() then stop(L.qolStopped); return end
    if not acknowledged(run.pending) then return end
    run.pending, run.collected = nil, run.collected + 1
    updateBar()
    if not ns.Call(ns.Api(C_Timer, "After"), 0.5, function()
        if job == run then advance() end
    end) then stop(L.qolUnavailable) end
end

local function click()
    if job then stop(L.qolStopped); return end
    if not active() or not ready or uncertain or not available() then return end
    job, status = { collected = 0 }, nil
    updateBar()
    advance()
end

function ns.RefreshMailCollect()
    local mailbox = open and ns.QolEnabled(feature) and ns.Value(MailFrame, "table")
    local inbox = mailbox and ns.Value(InboxFrame, "table")
    if not inbox then
        if job then stop(L.qolStopped) end
        call(bar, "Hide")
        return
    end
    if not bar then
        bar = ns.QolBar(mailbox, inbox, L.mailCollectButton, click)
        if not call(bar, "SetScript", "OnHide", function() if job then stop(L.qolStopped) end end) then
            bar = nil
            return
        end
    end
    updateBar()
    call(bar, "Show")
end

local function close()
    open, ready, uncertain, job, status = false, false, false, nil, nil
    ns.RefreshMailCollect()
end

ns.On("MAIL_SHOW", function()
    if open then return end
    open = true
    ns.RefreshMailCollect()
    if not bar then ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshMailCollect) end
end)
ns.On("MAIL_INBOX_UPDATE", inboxUpdate)
ns.On("MAIL_FAILED", function() if job and job.pending then stop(L.mailCollectTimeout) end end)
ns.On("MAIL_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("PLAYER_REGEN_DISABLED", function() if job then stop(L.qolStopped) end end)
ns.On("ADDON_LOADED", function() if open then ns.RefreshMailCollect() end end)
