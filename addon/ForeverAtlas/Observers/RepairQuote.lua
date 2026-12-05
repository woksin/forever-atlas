local _, ns = ...

ns.Capability("repairQuote", function()
    return ns.Value(CanMerchantRepair, "function") ~= nil and ns.Value(GetRepairAllCost, "function") ~= nil
end)

-- Capture while the player-opened merchant is still available. A non-repair merchant,
-- a missing API or an unreadable quote must not erase the last usable repairer visit.
ns.ObserveEvent("repairQuote", "MERCHANT_SHOW", function()
    if not ns.db or not ns.character or not ns.Enabled("repairQuote") then return end
    if ns.Read(CanMerchantRepair, "boolean") ~= true then return end
    local ok, cost, needed = ns.Call(GetRepairAllCost)
    cost = ok and ns.Integer(cost, 0, 9007199254740991)
    needed = ns.Value(needed, "boolean")
    if not cost or needed ~= (cost > 0) then return end
    ns.SetSection("repairQuote", { version = 1, completeness = "complete", copper = cost, unverified = true })
end)
