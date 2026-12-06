local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call, read, paint, label = slots.Call, slots.Read, slots.Paint, slots.Label
local pageSize, width = 4, 324
local panel, auctionOpen, bagsChanged, renderedCache, highlighted
local page = 1

local function enabled()
    return ns.db and ns.db.settings.auctionPostHelper == true
end

local function currentCache()
    if not enabled() or not ns.Enabled("bags") then return end
    local cache = ns.CachedSell()
    if cache and cache.schema >= 2 then return cache end
end

local function postSlots(cache)
    if not ns.Enabled("bags") then return {}, L.sellSlotsDisabled end
    if not cache then return {}, L.auctionPostUnavailable end
    local matches, notice = slots.Matching(cache)
    local posts = {}
    for _, item in ipairs(matches) do
        if item.actions.post then posts[#posts + 1] = item end
    end
    return posts, notice or (#posts == 0 and L.auctionPostEmpty or nil)
end

local function clearHighlight()
    highlighted = nil
    if panel then call(panel.highlight, "Hide") end
end

local function clearSelection()
    clearHighlight()
    if not panel or not panel.price then return end
    call(panel.price, "ClearFocus")
    call(panel.price, "Hide")
    call(panel.priceLabel, "Hide")
    panel.price.value = nil
    call(panel.price, "SetText", "")
end

local function showPrice(item)
    -- Keep decisions protect every matching copy: there is no slot identity in the export.
    if item.actions.keep or not panel.price then return end
    panel.price.value = string.format("%.0f", item.actions.post.unitCopper)
    if call(panel.price, "SetText", panel.price.value) then
        call(panel.priceLabel, "Show")
        call(panel.price, "Show")
    end
end

local function locate(item)
    if ns.InCombat() or not auctionOpen or not read(panel, "IsVisible", "boolean") then return end
    if not renderedCache or currentCache() ~= renderedCache or not slots.MatchesLiveSlot(item) then
        ns.RefreshAuctionPost()
        return
    end
    clearSelection()
    highlighted = slots.Highlight(panel.highlight, item)
    call(panel.notice, "SetText", highlighted and panel.status or L.sellSlotHighlightUnavailable)
    showPrice(item)
end

local function makeRow(frame, index)
    local row = ns.Read(CreateFrame, "table", "Button", nil, frame)
    if not row then return end
    call(row, "SetPoint", "TOPLEFT", frame, "TOPLEFT", 8, -65 - (index - 1) * 48)
    call(row, "SetSize", width - 16, 45)
    call(row, "SetHighlightTexture", "Interface\\Buttons\\UI-Listbox-Highlight2", "ADD")
    row.title = label(row, "GameFontNormal", 5, -3, false)
    row.detail = label(row, "GameFontHighlightSmall", 5, -18, false)
    row.evidence = label(row, "GameFontHighlightSmall", 5, -31, false)
    if not (row.title and row.detail and row.evidence and paint(row, 0.16, 0.19, 0.22, 1)) then return end
    call(row, "SetScript", "OnClick", function(self) if self.item then locate(self.item) end end)
    return row
end

local function showRow(row, item)
    row.item = item
    if not item then call(row, "Hide"); return end
    local post = item.actions.post
    local action = item.actions.keep and L.sellSlotKeep or L.auctionPostAction
    call(row.title, "SetText", string.format(L.sellSlotRow, action, item.bag, item.slot, post.name))
    call(row.detail, "SetText", string.format(L.sellSlotValue, item.quantity, post.unitCopper))
    call(row, "Show")
end

local function updateAge()
    if not renderedCache then return end
    local age = ns.Age(renderedCache.generatedAt)
    if panel.age == age then return end
    panel.age = age
    for _, row in ipairs(panel.rows) do
        if row.item then
            local post = row.item.actions.post
            local evidence = post.reasonCode
            if post.stackSize then
                evidence = string.format(L.auctionPostRule, L.sellReasons[evidence], post.quantity, post.stackSize, post.durationHours)
            end
            call(row.evidence, "SetText", string.format(L.auctionPostEvidence, evidence, age))
        end
    end
end

local function update(self, elapsed)
    self.elapsed = self.elapsed + elapsed
    if self.elapsed < 0.25 then return end
    self.elapsed = 0
    if not enabled() or bagsChanged or currentCache() ~= renderedCache then
        ns.RefreshAuctionPost()
        return
    end
    if highlighted and not slots.HighlightVisible(highlighted) then clearHighlight() end
    updateAge()
end

local function pageButton(frame, anchor, x, text, delta)
    return slots.PageButton(frame, anchor, x, text, function()
        page = page + delta
        ns.RefreshAuctionPost()
    end)
end

local function buildPriceField(frame)
    -- ExportAudience: Private. Copy into the player’s own game form.
    local price = ns.Read(CreateFrame, "table", "EditBox", nil, frame, "InputBoxTemplate")
    if not price then return end
    call(price, "Hide")
    if not call(price, "SetAutoFocus", false) then return end
    call(price, "SetPoint", "TOPRIGHT", frame, "TOPRIGHT", -12, -285)
    call(price, "SetSize", 112, 22)
    call(price, "SetScript", "OnEditFocusGained", function(self) call(self, "HighlightText") end)
    call(price, "SetScript", "OnEscapePressed", function(self) call(self, "ClearFocus") end)
    call(price, "SetScript", "OnTextChanged", function(self, userInput)
        if ns.Value(userInput, "boolean") then call(self, "SetText", self.value or "") end
    end)
    frame.priceLabel = label(frame, "GameFontHighlightSmall", 10, -290, false)
    if not frame.priceLabel then return end
    call(frame.priceLabel, "SetText", L.auctionPostCopyPrice)
    call(frame.priceLabel, "Hide")
    frame.price = price
end

local function build(auction)
    local frame = ns.Read(CreateFrame, "table", "Frame", nil, auction)
    if not frame then return end
    call(frame, "Hide")
    -- Anchor to Blizzard's auction frame regardless of which addon owns the selected tab.
    if not call(frame, "SetPoint", "TOPLEFT", auction, "TOPRIGHT", 4, -12) then return end
    call(frame, "SetSize", width, 344)
    call(frame, "SetFrameStrata", "DIALOG")
    if not paint(frame, 0.08, 0.11, 0.14, 0.98) then return end
    local title = label(frame, "GameFontNormal", 10, -9, false)
    local intro = label(frame, "GameFontHighlightSmall", 10, -28, true)
    frame.notice = label(frame, "GameFontHighlightSmall", 10, -260, true)
    if not (title and intro and frame.notice) then return end
    call(title, "SetText", L.auctionPostTitle)
    call(intro, "SetText", L.auctionPostIntro)
    frame.rows = {}
    for i = 1, pageSize do
        frame.rows[i] = makeRow(frame, i)
        if not frame.rows[i] then return end
    end
    frame.previous = pageButton(frame, "BOTTOMLEFT", 8, L.sellSlotsPrevious, -1)
    frame.next = pageButton(frame, "BOTTOMRIGHT", -8, L.sellSlotsNext, 1)
    if not (frame.previous and frame.next) then return end
    frame.highlight = slots.HighlightOverlay(frame)
    buildPriceField(frame)
    frame.elapsed = 0
    call(frame, "SetScript", "OnUpdate", update)
    call(frame, "SetScript", "OnHide", clearSelection)
    return frame
end

function ns.RefreshAuctionPost()
    bagsChanged = false
    clearSelection()
    local auction = auctionOpen and enabled() and ns.Value(AuctionFrame, "table")
    if not auction then
        call(panel, "Hide")
        page, renderedCache = 1, nil
        if panel then
            for _, row in ipairs(panel.rows) do row.item = nil end
        end
        return
    end
    panel = panel or build(auction)
    if not panel then return end
    renderedCache = currentCache()
    local items, notice = postSlots(renderedCache)
    page = math.max(1, math.min(page, math.ceil(#items / pageSize)))
    for i, row in ipairs(panel.rows) do showRow(row, items[(page - 1) * pageSize + i]) end
    panel.age = nil
    updateAge()
    panel.status = notice or ""
    call(panel.notice, "SetText", panel.status)
    call(panel.previous, "SetShown", page > 1)
    call(panel.next, "SetShown", page * pageSize < #items)
    call(panel, "Show")
end

ns.On("AUCTION_HOUSE_SHOW", function()
    auctionOpen, page = true, 1
    ns.RefreshAuctionPost()
    if enabled() and not ns.Value(AuctionFrame, "table") then
        -- Blizzard's auction UI can load on demand in response to the same event.
        ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshAuctionPost)
    end
end)

local function close()
    auctionOpen = false
    ns.RefreshAuctionPost()
end

ns.On("AUCTION_HOUSE_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)

local function bagChanged()
    if auctionOpen and enabled() then bagsChanged = true end
end

ns.On("BAG_UPDATE", bagChanged)
ns.On("BAG_UPDATE_DELAYED", bagChanged)
