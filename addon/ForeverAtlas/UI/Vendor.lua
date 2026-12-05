local _, ns = ...
local L = ns.L
local pageSize, width = 5, 324
local panel, merchantOpen, bagsChanged
local rows, page, renderedCache = {}, 1, nil
local highlighted

local function call(widget, method, ...)
    if widget then return ns.Call(widget[method], widget, ...) end
end

local function read(widget, method, kind)
    if widget then return ns.Read(widget[method], kind, widget) end
end

local function currentCache()
    if ns.db and ns.db.settings.vendorHelper == true and ns.Enabled("bags") then return ns.CachedSell() end
end

local function matchingSlots(cache)
    if not cache then return {}, L.sellUnavailable end
    local bags = ns.ReadBags()
    if not bags then return {}, L.sellBagsUnavailable end
    local byId = {}
    for _, decision in ipairs(cache.items) do
        local actions = byId[decision.itemId] or {}
        actions[decision.action] = decision
        byId[decision.itemId] = actions
    end
    -- Advice is grouped by item ID, not slot. Protect all matching copies when actions disagree.
    local keep, review, vendor = {}, {}, {}
    for _, item in ipairs(bags.items) do
        local actions = byId[item.itemId]
        if actions and (actions.keep or actions.vendor) then
            local decision = actions.keep or actions.vendor
            local target = actions.keep and keep or actions.post and review or vendor
            local bag, slot = item.location:match("^bag:(%d+):(%d+)$")
            if bag and slot then
                target[#target + 1] = { itemId = item.itemId, quantity = item.quantity, bag = tonumber(bag), slot = tonumber(slot),
                    decision = decision, hasPost = actions.post ~= nil }
            end
        end
    end
    for _, item in ipairs(review) do keep[#keep + 1] = item end
    for _, item in ipairs(vendor) do keep[#keep + 1] = item end
    local notice = bags.completeness ~= "complete" and L.vendorPartial or (#keep == 0 and L.vendorEmpty or nil)
    return keep, notice
end

local function clearHighlight()
    highlighted = nil
    if panel then call(panel.highlight, "Hide") end
end

local function slotButton(bag, slot)
    local frameCount = ns.Integer(NUM_CONTAINER_FRAMES, 1, 64) or 13
    local buttonCount = ns.Integer(MAX_CONTAINER_ITEMS, 1, 120) or 48
    for index = 1, frameCount do
        local name = "ContainerFrame" .. index
        local frame = ns.Value(_G[name], "table")
        if read(frame, "IsVisible", "boolean") and read(frame, "GetID", "number") == bag then
            -- The button's numeric ID is its slot; its name can be in reverse order.
            for i = 1, buttonCount do
                local button = ns.Value(_G[name .. "Item" .. i], "table")
                if read(button, "IsVisible", "boolean") and read(button, "GetID", "number") == slot then return button, frame end
            end
        end
    end
end

local function locate(item)
    clearHighlight()
    if ns.InCombat() or not merchantOpen or not read(panel, "IsVisible", "boolean") then return end
    local itemId, quantity = ns.ReadBagSlot(item.bag, item.slot)
    if not renderedCache or currentCache() ~= renderedCache or itemId ~= item.itemId or quantity ~= item.quantity then
        ns.RefreshVendor()
        return
    end
    local button, bagFrame = slotButton(item.bag, item.slot)
    if not button and ns.Call(OpenBag, item.bag) then button, bagFrame = slotButton(item.bag, item.slot) end
    if button and panel.highlight then
        call(panel.highlight, "ClearAllPoints")
        if call(panel.highlight, "SetAllPoints", button) and call(panel.highlight, "Show") then
            highlighted = { button = button, frame = bagFrame, item = item }
            call(panel.notice, "SetText", panel.status)
            return
        end
    end
    call(panel.notice, "SetText", L.vendorHighlightUnavailable)
end

local function paint(frame, r, g, b, a)
    local texture = ns.Read(frame.CreateTexture, "table", frame, nil, "BACKGROUND")
    return call(texture, "SetAllPoints", frame) and call(texture, "SetColorTexture", r, g, b, a)
end

local function label(parent, font, x, y, wrap)
    local text = ns.Read(parent.CreateFontString, "table", parent, nil, "ARTWORK", font)
    call(text, "SetPoint", "TOPLEFT", parent, "TOPLEFT", x, y)
    call(text, "SetPoint", "TOPRIGHT", parent, "TOPRIGHT", -x, y)
    call(text, "SetJustifyH", "LEFT")
    call(text, "SetWordWrap", wrap)
    return text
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
    local button = ns.Read(CreateFrame, "table", "Button", nil, frame, "UIPanelButtonTemplate")
    call(button, "SetPoint", anchor, frame, anchor, x, 7)
    call(button, "SetSize", 120, 22)
    call(button, "SetText", text)
    call(button, "SetScript", "OnClick", function()
        page = page + delta
        ns.RefreshVendor()
    end)
    return button
end

local function update(self, elapsed)
    self.elapsed = self.elapsed + elapsed
    if self.elapsed < 0.25 then return end
    self.elapsed = 0
    if bagsChanged or currentCache() ~= renderedCache then
        ns.RefreshVendor()
    elseif highlighted then
        local item = highlighted.item
        if not read(highlighted.button, "IsVisible", "boolean") or read(highlighted.button, "GetID", "number") ~= item.slot
            or read(highlighted.frame, "GetID", "number") ~= item.bag then clearHighlight() end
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
    frame.previous = pageButton(frame, "BOTTOMLEFT", 8, L.vendorPrevious, -1)
    frame.next = pageButton(frame, "BOTTOMRIGHT", -8, L.vendorNext, 1)
    if not (frame.previous and frame.next) then return end
    local highlight = ns.Read(CreateFrame, "table", "Frame", nil, frame)
    if highlight and paint(highlight, 1, 0.78, 0.16, 0.48) then
        call(highlight, "SetFrameStrata", "TOOLTIP")
        call(highlight, "Hide")
        frame.highlight = highlight
    end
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
    local action = keep and L.vendorKeep or item.hasPost and L.vendorReview or L.vendorAction
    local detail = keep and string.format(L.vendorKeepDetail, item.quantity, decision.reason)
        or string.format(L.vendorValue, item.quantity, decision.unitCopper)
    call(row.title, "SetText", string.format(L.vendorRow, action, item.bag, item.slot, decision.name))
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
        items, notice = {}, L.vendorBagsDisabled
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
