local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call = slots.Call
local panel, open, renderedCache, notice, dirty
local page, pageSize, listLimit, width = 1, 5, 100, 366

local function cache()
    local data = ns.Enabled("bags") and ns.CachedSell()
    if data and data.schema >= 2 then return data end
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
    notice = nil
    ns.RefreshVendorJunk()
end

local function protect(item)
    if not open or not item or ns.InCombat() or not ns.QolEnabled("vendorJunk") then return end
    if #ns.NeverSellItems() >= listLimit then notice = L.junkListFull
    else
        local list = neverSell()
        list[item.id] = item.name
        ns.db.settings.vendorNeverSell = list
        ns.Touch()
        notice = string.format(L.junkProtected, item.name)
    end
    ns.RefreshVendorJunk()
end

local function decisions(data)
    local byId = {}
    for _, row in ipairs(data and data.items or {}) do
        local entry = byId[row.itemId] or {}
        byId[row.itemId] = entry
        entry[row.action] = row
    end
    return byId
end

local function describe(item, decision, hasCache, bagsComplete, protected)
    if protected then return L.junkLocalKeep end
    if decision.keep then return string.format(L.junkKeep, decision.keep.reason) end
    if decision.post then return L.junkPost end
    if item.copper == 0 then return L.junkNoValue end
    if not item.copper then return L.junkUnknownValue end
    if not hasCache then return L.junkUnverified end
    if not bagsComplete then return L.junkIncomplete end
    local vendor = decision.vendor
    if not vendor then return L.junkNoAdvice end
    if item.quantity > vendor.remaining then return L.junkBeyondAdvice end
    vendor.remaining = vendor.remaining - item.quantity
    item.suggested = true
    return L.junkSuggested
end

local function scan(api, bags, data)
    local byId, protected = decisions(data), neverSell()
    -- Keep the validated cache immutable; only allocate advice quantities in this display pass.
    for _, entry in pairs(byId) do
        if entry.vendor then entry.vendor = { remaining = entry.vendor.quantity } end
    end
    local items, total, suggested = {}, 0, 0
    local partial = bags.completeness ~= "complete"
    for _, entry in ipairs(bags.items) do
        local ok, name, _, quality, _, _, _, _, _, _, _, unit = ns.Call(api, entry.itemId)
        quality = ok and ns.Integer(quality, 0)
        if not quality then partial = true end
        if quality == 0 then
            unit = ns.Integer(unit, 0, 2147483647)
            if not unit then partial = true end
            local item = {
                id = entry.itemId, location = entry.location, quantity = entry.quantity,
                name = ns.Plain(name, 128) or string.format(L.junkItemId, entry.itemId),
                copper = unit and unit * entry.quantity,
            }
            item.detail = describe(item, byId[item.id] or {}, data ~= nil, bags.completeness == "complete", protected[item.id] ~= nil)
            total = total + (item.copper or 0)
            if item.suggested then suggested = suggested + item.copper end
            items[#items + 1] = item
        end
    end
    return items, string.format(partial and L.junkPartialTotals or L.junkTotals, ns.Copper(total), ns.Copper(suggested))
end

local function rows()
    if not ns.Enabled("bags") then return {}, L.sellSlotsDisabled end
    local api = ns.Api(C_Item, "GetItemInfo", GetItemInfo)
    if not api then return {}, L.qolUnavailable end
    local bags = ns.ReadBags()
    if not bags then return {}, L.junkBagsUnknown end
    return scan(api, bags, renderedCache)
end

local function showRow(row, item)
    row.item = item
    if not item then call(row.frame, "Hide"); return end
    local bag, slot = item.location:match("^bag:(%d+):(%d+)$")
    local location = bag and string.format(L.junkSlot, bag, slot) or item.location
    local price = item.copper and ns.Copper(item.copper) or L.junkUnknownValue
    call(row.title, "SetText", string.format(L.junkRow, location, price, item.quantity, item.name))
    call(row.detail, "SetText", item.detail)
    local color = item.suggested and 0.55 or 0.9
    call(row.detail, "SetTextColor", color, 1, color)
    call(row.protect, neverSell()[item.id] and "Hide" or "Show")
    call(row.frame, "Show")
end

local function changePage(delta)
    notice = nil
    page = page + delta
    ns.RefreshVendorJunk()
end

local function buildRow(frame, index)
    local row = { frame = ns.Read(CreateFrame, "table", "Frame", nil, frame) }
    if not row.frame then return end
    call(row.frame, "SetPoint", "TOPLEFT", frame, "TOPLEFT", 8, -94 - (index - 1) * 35)
    call(row.frame, "SetSize", width - 16, 34)
    row.title = slots.Label(row.frame, "GameFontHighlightSmall", 0, -1, false)
    row.detail = slots.Label(row.frame, "GameFontHighlightSmall", 0, -16, false)
    row.protect = ns.QolButton(row.frame, width - 101, -4, 85, L.junkIgnore, function() protect(row.item) end)
    if row.title and row.detail and row.protect
        and call(row.title, "SetPoint", "TOPRIGHT", row.frame, "TOPRIGHT", -90, -1)
        and call(row.detail, "SetPoint", "TOPRIGHT", row.frame, "TOPRIGHT", -90, -16) then return row end
end

local function build(merchant)
    local frame = ns.QolPanel(merchant, merchant, 4, width, 302, L.junkTitle)
    if not frame then return end
    frame.intro = slots.Label(frame, "GameFontHighlightSmall", 8, -28, true)
    frame.status = slots.Label(frame, "GameFontHighlightSmall", 8, -50, true)
    frame.previous = slots.PageButton(frame, "BOTTOMLEFT", 8, L.sellSlotsPrevious, function() changePage(-1) end)
    frame.next = slots.PageButton(frame, "BOTTOMRIGHT", -8, L.sellSlotsNext, function() changePage(1) end)
    if not (frame.intro and frame.status and frame.previous and frame.next) then return end
    frame.rows = {}
    for index = 1, pageSize do
        frame.rows[index] = buildRow(frame, index)
        if not frame.rows[index] then return end
    end
    local elapsed = 0
    call(frame, "SetScript", "OnUpdate", function(_, delta)
        elapsed = elapsed + delta
        if elapsed < 1 then return end
        elapsed = 0
        if dirty then notice = nil end
        if dirty or cache() ~= renderedCache then ns.RefreshVendorJunk() end
    end)
    return frame
end

function ns.RefreshVendorJunk()
    dirty = nil
    local merchant = open and ns.QolEnabled("vendorJunk") and ns.Value(MerchantFrame, "table")
    if not merchant then call(panel, "Hide"); return end
    panel = panel or build(merchant)
    if not panel then return end
    renderedCache = cache()
    local items, totals = rows()
    page = math.max(1, math.min(page, math.ceil(#items / pageSize)))
    for index, row in ipairs(panel.rows) do showRow(row, items[(page - 1) * pageSize + index]) end
    call(panel.intro, "SetText", L.junkManual)
    call(panel.status, "SetText", notice and (totals .. "\n" .. notice) or totals)
    call(panel.previous, page > 1 and "Show" or "Hide")
    call(panel.next, page * pageSize < #items and "Show" or "Hide")
    call(panel, "Show")
end

local function changed()
    if open then notice = nil; ns.RefreshVendorJunk() end
end

local function close()
    open, notice, renderedCache, page = false, nil, nil, 1
    ns.RefreshVendorJunk()
end

ns.On("MERCHANT_SHOW", function()
    open, notice, page = true, nil, 1
    ns.RefreshVendorJunk()
    if not panel and ns.QolEnabled("vendorJunk") then ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshVendorJunk) end
end)
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("ADDON_LOADED", changed)
local function markDirty() if open then dirty = true end end
ns.On("BAG_UPDATE", markDirty)
ns.On("BAG_UPDATE_DELAYED", markDirty)
ns.On("MERCHANT_UPDATE", markDirty)
ns.On("GET_ITEM_INFO_RECEIVED", function(_, success)
    if ns.Value(success, "boolean") == true then markDirty() end
end)
