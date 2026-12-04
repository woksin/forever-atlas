-- Unverified in a live Forever client
local _, ns = ...

local function capture()
    local firstSlot = ns.Integer(INVSLOT_FIRST_EQUIPPED, 0)
    local lastSlot = ns.Integer(INVSLOT_LAST_EQUIPPED, 0)
    if type(GetInventoryItemID) ~= "function" or not firstSlot or not lastSlot
        or lastSlot < firstSlot or lastSlot - firstSlot > 30 then
        return
    end
    local slots = {}
    local complete = true
    for slot = firstSlot, lastSlot do
        local value = GetInventoryItemID("player", slot)
        if ns.IsSecret(value) then
            complete = false
        elseif value ~= nil then
            local itemId = ns.Integer(value, 1)
            if itemId then
                table.insert(slots, { slot = slot, itemId = itemId })
            else
                complete = false
            end
        end
    end
    ns.SetSection("equipment", { completeness = complete and "complete" or "partial", slots = slots })
end

ns.Observe(capture, "PLAYER_LOGIN", "PLAYER_EQUIPMENT_CHANGED")
