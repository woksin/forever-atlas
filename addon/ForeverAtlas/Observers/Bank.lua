local _, ns = ...
local open = false

ns.On("BANKFRAME_OPENED", function() open = true end)
ns.On("BANKFRAME_CLOSED", function() open = false end)
ns.On("PLAYER_ENTERING_WORLD", function() open = false end)
ns.Capability("bank", function() return ns.BagIndex("Bank", BANK_CONTAINER) ~= nil end)

local function capture()
    if not open then return end
    local bank = ns.BagIndex("Bank", BANK_CONTAINER)
    local bagCount = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS, 0, 12) or ns.Integer(NUM_BAG_SLOTS, 0, 12)
    local bankBagCount = ns.Integer(NUM_BANKBAGSLOTS, 0, 24)
    local first = ns.BagIndex("BankBag_1") or (bagCount and bagCount + 1)
    local last = first and bankBagCount and first + bankBagCount - 1
    local section = ns.ReadContainers(bank, first, last, "bank")
    if section then ns.SetSection("bank", section) end
end

ns.Observe("bank", capture, "BANKFRAME_OPENED", "PLAYERBANKSLOTS_CHANGED", "PLAYERBANKBAGSLOTS_CHANGED", "BAG_UPDATE_DELAYED")
