local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read, paint, label = slots.Call, slots.Read, slots.Paint, slots.Label
local pageSize, width = 5, 324
local panel, merchantOpen, bagsChanged
local rows, page, renderedCache = {}, 1, nil
local highlighted

local function currentCache()
    if ns.db and ns.db.settings.vendorHelper == true and ns.Enabled("bags") then return ns.CachedSell() end
end

local function matchingSlots(cache)
    local matches, notice = slots.Matching(cache)
    -- Protect all matching copies when actions disagree.
    local keep, review, vendor = {}, {}, {}
    for _, item in ipairs(matches) do
        local actions = item.actions
        if actions.keep or actions.vendor then
            item.decision = actions.keep or actions.vendor
            item.hasPost = actions.post ~= nil
            local target = actions.keep and keep or actions.post and review or vendor
            target[#target + 1] = item
        end
    end
    for _, item in ipairs(review) do keep[#keep + 1] = item end
    for _, item in ipairs(vendor) do keep[#keep + 1] = item end
    return keep, notice or (#keep == 0 and L.vendorEmpty or nil)
end

local function clearHighlight()
    highlighted = nil
    if panel then call(panel.highlight, "Hide") end
end

local function locate(item)
    clearHighlight()
    if ns.InCombat() or not merchantOpen or not read(panel, "IsVisible", "boolean") then return end
    local sameSlot = slots.MatchesLiveSlot(item)
    if not renderedCache or currentCache() ~= renderedCache or not sameSlot then
        ns.RefreshVendor()
        return
    end
    highlighted = slots.Highlight(panel.highlight, item)
    call(panel.notice, "SetText", highlighted and panel.status or L.sellSlotHighlightUnavailable)
end

local function makeRow(frame, index)
    local row = ns.Read(CreateFrame, "table", "Button", nil, frame)
    if not row then return end
    call(row, "SetPoint", "TOPLEFT", frame, "TOPLEFT", 8, -65 - (index - 1) * 36)
    call(row, "SetSize", width - 16, 33)
    call(row, "SetHighlightTexture", "Interface\\Buttons\\UI-Listbox-Highlight2", "ADD")
    row.title = label(row, "GameFontNormal", 5, -3, false)
    row.detail = label(row, "GameFontHighlightSmall", 5, -18, false)
    if not (row.title and row.detail and paint(row, 0.16, 0.19, 0.22, 1)) then return end
    call(row, "SetScript", "OnClick", function(self) if self.item then locate(self.item) end end)
    return row
end

local function pageButton(frame, anchor, x, text, delta)
    return slots.PageButton(frame, anchor, x, text, function()
        page = page + delta
        ns.RefreshVendor()
    end)
end

local function update(self, elapsed)
    self.elapsed = self.elapsed + elapsed
    if self.elapsed < 0.25 then return end
    self.elapsed = 0
    if bagsChanged or currentCache() ~= renderedCache then
        ns.RefreshVendor()
    elseif highlighted and not slots.HighlightVisible(highlighted) then
        clearHighlight()
    end
end

local function build(merchant)
    local frame = ns.Read(CreateFrame, "table", "Frame", nil, merchant)
    if not frame then return end
    call(frame, "Hide")
    call(frame, "SetPoint", "TOPLEFT", merchant, "TOPRIGHT", 4, -12)
    call(frame, "SetSize", width, 300)
    call(frame, "SetClampedToScreen", true)
    call(frame, "SetFrameStrata", "DIALOG")
    if not paint(frame, 0.08, 0.11, 0.14, 0.98) then return end
    local title = label(frame, "GameFontNormal", 10, -9, false)
    local intro = label(frame, "GameFontHighlightSmall", 10, -28, true)
    frame.notice = label(frame, "GameFontHighlightSmall", 10, -247, true)
    if not (title and intro and frame.notice) then return end
    call(title, "SetText", L.vendorTitle)
    call(intro, "SetText", L.vendorIntro)
    for i = 1, pageSize do
        rows[i] = makeRow(frame, i)
        if not rows[i] then return end
    end
    frame.previous = pageButton(frame, "BOTTOMLEFT", 8, L.sellSlotsPrevious, -1)
    frame.next = pageButton(frame, "BOTTOMRIGHT", -8, L.sellSlotsNext, 1)
    if not (frame.previous and frame.next) then return end
    frame.highlight = slots.HighlightOverlay(frame)
    frame.elapsed = 0
    call(frame, "SetScript", "OnUpdate", update)
    call(frame, "SetScript", "OnHide", clearHighlight)
    return frame
end

local function showRow(row, item)
    row.item = item
    if not item then call(row, "Hide"); return end
    local decision = item.decision
    local keep = decision.action == "keep"
    local action = keep and L.sellSlotKeep or item.hasPost and L.vendorReview or L.vendorAction
    local detail = keep and string.format(L.vendorKeepDetail, item.quantity, decision.reason)
        or string.format(L.sellSlotValue, item.quantity, decision.unitCopper)
    call(row.title, "SetText", string.format(L.sellSlotRow, action, item.bag, item.slot, decision.name))
    call(row.detail, "SetText", detail)
    call(row, "Show")
end

function ns.RefreshVendor()
    bagsChanged = false
    clearHighlight()
    local merchant = merchantOpen and ns.Value(MerchantFrame, "table")
    if not merchant or not ns.db or ns.db.settings.vendorHelper ~= true then
        call(panel, "Hide")
        page, renderedCache = 1, nil
        for _, row in ipairs(rows) do row.item = nil end
        return
    end
    panel = panel or build(merchant)
    if not panel then return end
    renderedCache = currentCache()
    local items, notice
    if ns.Enabled("bags") then
        items, notice = matchingSlots(renderedCache)
    else
        items, notice = {}, L.sellSlotsDisabled
    end
    page = math.max(1, math.min(page, math.ceil(#items / pageSize)))
    for i, row in ipairs(rows) do showRow(row, items[(page - 1) * pageSize + i]) end
    panel.status = notice or ""
    call(panel.notice, "SetText", panel.status)
    call(panel.previous, "SetShown", page > 1)
    call(panel.next, "SetShown", page * pageSize < #items)
    call(panel, "Show")
end

local function close()
    merchantOpen = false
    ns.RefreshVendor()
end

ns.On("MERCHANT_SHOW", function()
    merchantOpen, page = true, 1
    ns.RefreshVendor()
end)
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
local function bagChanged()
    if merchantOpen then bagsChanged = true end
end

ns.On("BAG_UPDATE", bagChanged)
ns.On("BAG_UPDATE_DELAYED", bagChanged)
