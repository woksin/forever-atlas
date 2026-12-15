local _, ns = ...
local open = false

ns.ObserveEvent("bank", "BANKFRAME_OPENED", function() open = true end)
ns.ObserveEvent("bank", "BANKFRAME_CLOSED", function() open = false end)
ns.ObserveEvent("bank", "PLAYER_ENTERING_WORLD", function() open = false end)
ns.Capability("bank", function() return ns.BagIndex("Bank", BANK_CONTAINER) ~= nil end)

local function capture()
    if not open then return end
    local bank = ns.BagIndex("Bank", BANK_CONTAINER) or -1
    local bagCount = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS, 0, 12) or ns.Integer(NUM_BAG_SLOTS, 0, 12) or 4
    local bankBagCount = ns.Integer(NUM_BANKBAGSLOTS, 0, 24) or 7
    local first = ns.BagIndex("BankBag_1") or (bagCount + 1)
    local section = ns.ReadContainers(bank, first, first + bankBagCount - 1, "bank", true)
    if section then ns.SetSection("bank", section) end
end

ns.Observe("bank", capture, "BANKFRAME_OPENED", "PLAYERBANKSLOTS_CHANGED", "PLAYERBANKBAGSLOTS_CHANGED", "BAG_UPDATE_DELAYED")
ns.GateScan("bank", function() return open end, "BANKFRAME_CLOSED", "PLAYER_ENTERING_WORLD")
