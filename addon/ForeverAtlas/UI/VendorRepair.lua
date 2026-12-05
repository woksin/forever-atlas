local _, ns = ...
local L, slots = ns.L, ns.SellSlots
local call = slots.Call
local panel, open

local function quote()
    local canRepair = ns.Read(CanMerchantRepair, "boolean")
    if canRepair == false then return L.repairUnavailableHere end
    if canRepair == nil then return L.qolUnavailable end
    local ok, cost, needed = ns.Call(GetRepairAllCost)
    cost, needed = ns.Integer(cost, 0, 2147483647), ns.Value(needed, "boolean")
    if not ok or not cost or needed == nil then return L.repairUnknown end
    local limit = ns.RepairLimitGold()
    if needed ~= (cost > 0) then return L.repairUnknown end
    local comparison = cost > limit * 10000 and L.repairAboveLimit or L.repairWithinLimit
    return string.format(comparison, ns.Copper(cost), limit)
end

local function build(merchant)
    local frame = ns.QolPanel(merchant, merchant, 4, 254, 86, L.repairTitle)
    if not frame then return end
    frame.status = slots.Label(frame, "GameFontHighlightSmall", 8, -29, true)
    if frame.status then return frame end
end

function ns.RefreshVendorRepair()
    local merchant = open and ns.QolEnabled("vendorRepair") and ns.Value(MerchantFrame, "table")
    if not merchant then call(panel, "Hide"); return end
    panel = panel or build(merchant)
    if not panel then return end
    local x = ns.QolEnabled("vendorJunk") and 374 or 4
    call(panel, "SetPoint", "TOPLEFT", merchant, "BOTTOMLEFT", x, -2)
    call(panel.status, "SetText", quote() .. "\n" .. L.repairManual)
    call(panel, "Show")
end

local function close()
    open = false
    ns.RefreshVendorRepair()
end

ns.On("MERCHANT_SHOW", function()
    open = true
    ns.RefreshVendorRepair()
    if ns.QolEnabled("vendorRepair") then ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshVendorRepair) end
end)
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("MERCHANT_UPDATE", ns.RefreshVendorRepair)
ns.On("UPDATE_INVENTORY_DURABILITY", ns.RefreshVendorRepair)
ns.On("ADDON_LOADED", function() if open then ns.RefreshVendorRepair() end end)
