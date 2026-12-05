local _, ns = ...
local slots = ns.SellSlots
local call = slots.Call

function ns.QolButton(frame, x, y, width, text, onClick)
    local button = ns.Read(CreateFrame, "table", "Button", nil, frame, "UIPanelButtonTemplate")
    if button and call(button, "SetPoint", "TOPLEFT", frame, "TOPLEFT", x, y)
        and call(button, "SetSize", width, 22) and call(button, "SetText", text)
        and call(button, "SetScript", "OnClick", onClick) then return button end
end

function ns.QolBar(anchor, parent, text, onClick)
    local bar = ns.Read(CreateFrame, "table", "Frame", nil, parent)
    if not bar then return end
    call(bar, "Hide")
    if not call(bar, "SetPoint", "TOPLEFT", anchor, "BOTTOMLEFT", 4, -2)
        or not call(bar, "SetSize", 316, 74) or not slots.Paint(bar, 0.08, 0.11, 0.14, 0.98) then return end
    call(bar, "SetClampedToScreen", true)
    bar.action = ns.QolButton(bar, 8, -6, 180, text, onClick)
    bar.status = slots.Label(bar, "GameFontHighlightSmall", 8, -34, true)
    if bar.action and bar.status then return bar end
end

function ns.RepairLimitGold()
    return ns.Integer(ns.db.settings.vendorRepairLimitGold, 0, 100) or 1
end
