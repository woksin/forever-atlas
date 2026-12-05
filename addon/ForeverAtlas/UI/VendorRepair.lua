local _, ns = ...
local visit

local function repair()
    if not ns.QolEnabled("vendorRepair") or ns.InCombat() then return end
    local merchant = ns.Value(MerchantFrame, "table")
    if not merchant or not ns.SellSlots.Read(merchant, "IsVisible", "boolean") then return end
    if ns.Read(CanMerchantRepair, "boolean") ~= true then return end
    local ok, cost, needed = ns.Call(GetRepairAllCost)
    cost = ns.Integer(cost, 1)
    if not ok or not cost or ns.Value(needed, "boolean") ~= true or cost > ns.RepairLimitGold() * 10000 then return end
    local money = ns.Integer(ns.Read(GetMoney, "number"), 0, 9007199254740991)
    if money and cost <= money then ns.Call(RepairAllItems, false) end
end

ns.On("MERCHANT_SHOW", function()
    if visit then return end
    local opened = {}
    visit = opened
    if not ns.QolEnabled("vendorRepair") then return end
    local function tryRepair() if visit == opened then repair() end end
    if not ns.Call(ns.Api(C_Timer, "After"), 0, tryRepair) then tryRepair() end
end)
local function close() visit = nil end
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_LEAVING_WORLD", close)
