local _, ns = ...
local slots = ns.SellSlots
local call = slots.Call

function ns.QolButton(frame, x, y, width, text, onClick)
    local button = ns.Read(CreateFrame, "table", "Button", nil, frame, "UIPanelButtonTemplate")
    if button and call(button, "SetPoint", "TOPLEFT", frame, "TOPLEFT", x, y)
        and call(button, "SetSize", width, 22) and call(button, "SetText", text)
        and call(button, "SetScript", "OnClick", onClick) then return button end
end

function ns.QolPanel(anchor, parent, x, width, height, text)
    local panel = ns.Read(CreateFrame, "table", "Frame", nil, parent)
    if not panel then return end
    call(panel, "Hide")
    if not call(panel, "SetPoint", "TOPLEFT", anchor, "BOTTOMLEFT", x, -2)
        or not call(panel, "SetSize", width, height) or not slots.Paint(panel, 0.08, 0.11, 0.14, 0.98) then return end
    call(panel, "SetClampedToScreen", true)
    local title = slots.Label(panel, "GameFontNormal", 8, -8, false)
    if title and call(title, "SetText", text) then return panel end
end

function ns.RepairLimitGold()
    return ns.Integer(ns.db.settings.vendorRepairLimitGold, 0, 100) or 1
end
