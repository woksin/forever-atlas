-- Unverified in a live Forever client
local _, ns = ...
local isOpen = false

ns.On("BANKFRAME_OPENED", function()
    isOpen = true
end)
ns.On("BANKFRAME_CLOSED", function()
    isOpen = false
end)

local function capture()
    if not isOpen then
        return
    end
    local bank = ns.BagIndex("Bank", BANK_CONTAINER)
    local bagCount = ns.Integer(NUM_BAG_SLOTS, 0)
    local bankBagCount = ns.Integer(NUM_BANKBAGSLOTS, 0)
    local firstBag = bagCount and bagCount + 1
    local lastBag = bagCount and bankBagCount and bagCount + bankBagCount
    local section = ns.ReadContainers(bank, firstBag, lastBag, "bank")
    if section then
        ns.SetSection("bank", section)
    end
end

ns.Observe(capture, "BANKFRAME_OPENED", "PLAYERBANKSLOTS_CHANGED")
