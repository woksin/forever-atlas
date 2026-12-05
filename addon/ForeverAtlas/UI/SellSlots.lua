local _, ns = ...
local L = ns.L
local slots = {}
ns.SellSlots = slots

local function call(widget, method, ...)
    if widget then return ns.Call(widget[method], widget, ...) end
end

local function read(widget, method, kind)
    if widget then return ns.Read(widget[method], kind, widget) end
end

slots.Call, slots.Read = call, read

function slots.Matching(cache)
    if not cache then return {}, L.sellUnavailable end
    local bags = ns.ReadBags()
    if not bags then return {}, L.sellBagsUnavailable end
    local byId = {}
    for _, decision in ipairs(cache.items) do
        local actions = byId[decision.itemId] or {}
        actions[decision.action] = decision
        byId[decision.itemId] = actions
    end
    -- The export groups advice by item ID; it cannot identify which copy gets which action.
    local matches = {}
    for _, item in ipairs(bags.items) do
        local actions = byId[item.itemId]
        if actions then
            local bag, slot = item.location:match("^bag:(%d+):(%d+)$")
            if bag and slot then
                matches[#matches + 1] = { itemId = item.itemId, quantity = item.quantity, bag = tonumber(bag), slot = tonumber(slot),
                    actions = actions }
            end
        end
    end
    return matches, bags.completeness ~= "complete" and L.sellSlotsPartial or nil
end

function slots.MatchesLiveSlot(item)
    local itemId, quantity = ns.ReadBagSlot(item.bag, item.slot)
    return itemId == item.itemId and quantity == item.quantity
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

function slots.Highlight(overlay, item)
    local button, bagFrame = slotButton(item.bag, item.slot)
    if not button and ns.Call(OpenBag, item.bag) then button, bagFrame = slotButton(item.bag, item.slot) end
    if button and overlay then
        call(overlay, "ClearAllPoints")
        if call(overlay, "SetAllPoints", button) and call(overlay, "Show") then
            return { button = button, frame = bagFrame, item = item }
        end
    end
end

function slots.HighlightVisible(highlighted)
    local item = highlighted.item
    return read(highlighted.button, "IsVisible", "boolean") and read(highlighted.button, "GetID", "number") == item.slot
        and read(highlighted.frame, "GetID", "number") == item.bag
end

function slots.Paint(frame, r, g, b, a)
    local texture = ns.Read(frame.CreateTexture, "table", frame, nil, "BACKGROUND")
    return call(texture, "SetAllPoints", frame) and call(texture, "SetColorTexture", r, g, b, a)
end

function slots.Label(parent, font, x, y, wrap)
    local text = ns.Read(parent.CreateFontString, "table", parent, nil, "ARTWORK", font)
    call(text, "SetPoint", "TOPLEFT", parent, "TOPLEFT", x, y)
    call(text, "SetPoint", "TOPRIGHT", parent, "TOPRIGHT", -x, y)
    call(text, "SetJustifyH", "LEFT")
    call(text, "SetWordWrap", wrap)
    return text
end

function slots.PageButton(frame, anchor, x, text, onClick)
    local button = ns.Read(CreateFrame, "table", "Button", nil, frame, "UIPanelButtonTemplate")
    call(button, "SetPoint", anchor, frame, anchor, x, 7)
    call(button, "SetSize", 120, 22)
    call(button, "SetText", text)
    call(button, "SetScript", "OnClick", onClick)
    return button
end

function slots.HighlightOverlay(frame)
    local overlay = ns.Read(CreateFrame, "table", "Frame", nil, frame)
    if overlay and slots.Paint(overlay, 1, 0.78, 0.16, 0.48) then
        call(overlay, "SetFrameStrata", "TOOLTIP")
        call(overlay, "Hide")
        return overlay
    end
end
