local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read = slots.Call, slots.Read
local feature, buybackLimit, listLimit = "vendorJunk", 12, 100
local bar, dialog, preview, job, status
local visit

local function itemAPI() return ns.Api(C_Item, "GetItemInfo", GetItemInfo) end
local function sellAPI() return ns.Api(C_Container, "UseContainerItem", UseContainerItem) end
local function timer() return ns.Api(C_Timer, "After") end

local function available()
    return itemAPI() and sellAPI() and timer() and ns.Value(GetNumBuybackItems, "function")
        and ns.Value(GetCursorInfo, "function") and ns.Api(C_Container, "GetContainerItemInfo", GetContainerItemInfo)
end

local function buybackCount()
    return ns.Integer(ns.Read(GetNumBuybackItems, "number"), 0, buybackLimit)
end

local function cursorEmpty()
    local ok, cursor = ns.Call(GetCursorInfo)
    return ok and not ns.IsSecret(cursor) and cursor == nil
end

local function cache()
    local data = ns.Enabled("bags") and ns.CachedSell()
    if data and data.schema == 2 then return data end
end

local function neverSell()
    return ns.Value(ns.db.settings.vendorNeverSell, "table") or {}
end

function ns.NeverSellItems()
    local items = {}
    for id, name in pairs(neverSell()) do
        if ns.Integer(id, 1) and ns.Plain(name, 128) then items[#items + 1] = { id = id, name = name } end
    end
    table.sort(items, function(a, b) return a.id < b.id end)
    return items
end

function ns.RemoveNeverSell(id)
    neverSell()[id] = nil
end

local function bagSlot(bag, slot)
    local modern = ns.Api(C_Container, "GetContainerItemInfo")
    if modern then
        local ok, data = ns.Call(modern, bag, slot)
        if not ok or ns.IsSecret(data) then return end
        if data == nil then return false end -- confirmed empty
        data = ns.Value(data, "table")
        if data then return ns.Value(data.hyperlink, "string"), data.stackCount, data.quality, data.isLocked end
    else
        local ok, texture, count, locked, quality, _, link, _, _, id = ns.Call(GetContainerItemInfo, bag, slot)
        if not ok or ns.IsSecret(texture) or ns.IsSecret(link) or ns.IsSecret(count) or ns.IsSecret(id) then return end
        if texture == nil and link == nil and id == nil and (count == nil or count == 0) then return false end
        return ns.Value(link, "string"), count, quality, locked
    end
end

local function greyStack(bag, slot, id, quantity)
    local link, count, quality, locked = bagSlot(bag, slot)
    if not link or ns.LinkID(link, "item") ~= id or ns.Integer(count, 1) ~= quantity
        or ns.Integer(quality, 0) ~= 0 or ns.Value(locked, "boolean") ~= false then return end
    local ok, name, _, itemQuality, _, _, _, _, _, _, _, sellCopper = ns.Call(itemAPI(), link)
    name, sellCopper = ns.Plain(name, 128), ns.Integer(sellCopper, 1)
    if ok and name and sellCopper and ns.Integer(itemQuality, 0) == 0 then
        return { bag = bag, slot = slot, id = id, quantity = quantity, link = link, name = name, copper = sellCopper * quantity }
    end
end

local function allowances(data)
    local allowed, blocked = {}, {}
    for _, row in ipairs(data.items) do
        if row.action == "vendor" then allowed[row.itemId] = row.quantity
        else blocked[row.itemId] = true end
    end
    for id in pairs(blocked) do allowed[id] = nil end
    return allowed
end

local function active()
    return visit and ns.QolEnabled(feature) and not ns.InCombat() and read(bar, "IsVisible", "boolean") == true
end

local function onMerchantTab()
    local merchant = ns.Value(MerchantFrame, "table")
    if not merchant then return false end
    local tab = ns.Read(PanelTemplates_GetSelectedTab, "number", merchant) or ns.Integer(merchant.selectedTab, 1)
    return tab == 1
end

local function renderBar()
    local text = status or (available() and L.junkIntro or L.qolUnavailable)
    if job then text = string.format(L.junkProgress, job.index - 1, #job.plan.items) end
    call(bar and bar.status, "SetText", text)
    call(bar and bar.action, "SetText", job and L.qolStop or L.junkPreview)
    call(bar and bar.action, "SetEnabled", job ~= nil or not not available())
end

local function clearPreview()
    preview = nil
    call(dialog, "Hide")
end

local function stop(reason)
    if job then status = string.format(L.junkResult, job.index - 1, reason) end
    job = nil
    clearPreview()
    renderBar()
end

local function planSale()
    if visit.uncertain then return nil, L.junkUnconfirmed end
    local data = cache()
    if not data then return nil, L.junkCacheRequired end
    local occupied = buybackCount()
    if not occupied or not cursorEmpty() then return nil, L.junkChanged end
    local limit = math.min(buybackLimit - occupied, buybackLimit - visit.attempted)
    if limit <= 0 then return nil, L.junkBuybackFull end
    local bags = ns.ReadBags()
    if not bags or bags.completeness ~= "complete" then return nil, L.junkBagsUnknown end
    local allowed, excluded = allowances(data), neverSell()
    local items, total = {}, 0
    for _, entry in ipairs(bags.items) do
        local id = entry.itemId
        local remaining = (allowed[id] or 0) - (visit.byId[id] or 0)
        if #items < limit and entry.quantity <= remaining and excluded[id] == nil then
            local bag, slot = entry.location:match("^bag:(%d+):(%d+)$")
            local item = bag and greyStack(tonumber(bag), tonumber(slot), id, entry.quantity)
            if item then
                items[#items + 1], total = item, total + item.copper
                allowed[id] = allowed[id] - item.quantity
            end
        end
    end
    if #items == 0 then return nil, L.junkNone end
    return { cache = data, occupied = occupied, items = items, total = total }
end

local sellNext
local function awaitSale(run, item, ticks)
    if job ~= run then return end
    if not active() then stop(L.qolStopped); return end
    local occupied, link = buybackCount(), bagSlot(item.bag, item.slot)
    if occupied == run.plan.occupied + run.index and link == false then
        visit.uncertain = false
        run.index = run.index + 1
        sellNext()
        return
    end
    if ticks == 0 or not ns.Call(timer(), 0.25, function() awaitSale(run, item, ticks - 1) end) then
        stop(L.junkUnconfirmed)
    end
end

sellNext = function()
    local run = job
    if not active() or not onMerchantTab() or not available() or cache() ~= run.plan.cache or not cursorEmpty() then
        stop(L.junkChanged)
        return
    end
    local item = run.plan.items[run.index]
    if not item then stop(L.junkDone); return end
    local occupied = buybackCount()
    if visit.attempted >= buybackLimit or not occupied or occupied >= buybackLimit
        or occupied ~= run.plan.occupied + run.index - 1 or neverSell()[item.id] ~= nil then stop(L.junkChanged); return end
    local live = greyStack(item.bag, item.slot, item.id, item.quantity)
    if not live or live.link ~= item.link or live.copper ~= item.copper then stop(L.junkChanged); return end
    if not ns.Call(timer(), 0.25, function() awaitSale(run, item, 11) end) then stop(L.qolUnavailable); return end
    visit.attempted, visit.uncertain = visit.attempted + 1, true
    visit.byId[item.id] = (visit.byId[item.id] or 0) + item.quantity
    renderBar()
    if not ns.Call(sellAPI(), item.bag, item.slot) then stop(L.junkUnconfirmed) end
end

local function confirm()
    if not preview or not read(dialog, "IsVisible", "boolean") or not active() then return end
    job = { plan = preview, index = 1 }
    clearPreview()
    sellNext()
end

local function protect(index)
    local item = preview and preview.items[index]
    if not item or not active() then return end
    if #ns.NeverSellItems() >= listLimit then status = L.junkListFull
    else
        local list = neverSell()
        list[item.id] = item.name
        ns.db.settings.vendorNeverSell = list
        ns.Touch()
        status = string.format(L.junkProtected, item.name)
    end
    clearPreview()
    renderBar()
end

local function buildDialog(merchant)
    local frame = ns.Read(CreateFrame, "table", "Frame", nil, merchant)
    if not frame then return end
    call(frame, "Hide")
    if not call(frame, "SetPoint", "CENTER", ns.Value(UIParent, "table"), "CENTER", 0, 0)
        or not slots.Paint(frame, 0.08, 0.11, 0.14, 0.98) then return end
    call(frame, "SetFrameStrata", "FULLSCREEN_DIALOG")
    call(frame, "SetClampedToScreen", true)
    call(frame, "EnableMouse", true)
    frame.title = slots.Label(frame, "GameFontNormal", 12, -10, true)
    frame.note = slots.Label(frame, "GameFontHighlightSmall", 12, -37, true)
    frame.rows = {}
    for index = 1, buybackLimit do
        local y = -72 - (index - 1) * 23
        local row = slots.Label(frame, "GameFontHighlightSmall", 12, y - 4, false)
        local ignore = ns.QolButton(frame, 303, y, 98, L.junkIgnore, function() protect(index) end)
        if not row or not ignore or not call(row, "SetPoint", "TOPRIGHT", frame, "TOPRIGHT", -113, y - 4) then return end
        frame.rows[index] = { label = row, ignore = ignore }
    end
    frame.confirm = slots.PageButton(frame, "BOTTOMRIGHT", -10, L.junkConfirm, confirm)
    local cancel = slots.PageButton(frame, "BOTTOMLEFT", 10, L.qolCancel, clearPreview)
    if frame.title and frame.note and frame.confirm and cancel then return frame end
end

local function showPreview(plan)
    dialog = dialog or buildDialog(ns.Value(MerchantFrame, "table"))
    if not dialog or not call(dialog, "SetSize", 414, 109 + 23 * #plan.items)
        or not call(dialog.title, "SetText", string.format(L.junkSummary, #plan.items, ns.Copper(plan.total)))
        or not call(dialog.note, "SetText", L.junkSummaryNote) then return false end
    for index, row in ipairs(dialog.rows) do
        local item = plan.items[index]
        if item and not call(row.label, "SetText", string.format(L.junkRow, item.quantity, item.name, ns.Copper(item.copper))) then
            return false
        end
        local visibility = item and "Show" or "Hide"
        if not call(row.label, visibility) or not call(row.ignore, visibility) then return false end
    end
    return call(dialog, "Show")
end

local function review()
    if job then stop(L.qolStopped); return end
    if not active() or not available() then return end
    clearPreview()
    if not onMerchantTab() then status = L.junkMerchantTab; renderBar(); return end
    local plan, reason = planSale()
    if plan and showPreview(plan) then preview, status = plan, nil
    else status = reason or L.qolUnavailable end
    renderBar()
end

function ns.RefreshVendorJunk()
    local merchant = visit and ns.QolEnabled(feature) and ns.Value(MerchantFrame, "table")
    if not merchant then
        stop(L.qolStopped)
        call(bar, "Hide")
        return
    end
    bar = bar or ns.QolBar(merchant, merchant, L.junkPreview, review)
    renderBar()
    call(bar, "Show")
end

local function close()
    visit, job, status = nil, nil, nil
    ns.RefreshVendorJunk()
end

ns.On("MERCHANT_SHOW", function()
    if not visit then visit, status = { attempted = 0, byId = {} }, nil end
    ns.RefreshVendorJunk()
    if ns.QolEnabled(feature) and not bar then ns.Call(timer(), 0, ns.RefreshVendorJunk) end
end)
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("PLAYER_REGEN_DISABLED", function() if job or preview then stop(L.qolStopped) end end)
ns.On("ADDON_LOADED", function() if visit then ns.RefreshVendorJunk() end end)
