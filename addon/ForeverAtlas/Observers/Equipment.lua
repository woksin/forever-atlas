local _, ns = ...

local function capture()
    local first = ns.Integer(INVSLOT_FIRST_EQUIPPED, 0, 30)
    local last = ns.Integer(INVSLOT_LAST_EQUIPPED, first or 0, 30)
    if not ns.capabilities.equipment or not first or not last then return end
    local slots, complete = {}, true
    for slot = first, last do
        local ok, item = ns.Call(GetInventoryItemID, "player", slot)
        if not ok or ns.IsSecret(item) then
            complete = false
        elseif item ~= nil then
            local itemId = ns.Integer(item, 1)
            if itemId then slots[#slots + 1] = { slot = slot, itemId = itemId } else complete = false end
        end
    end
    ns.SetSection("equipment", { completeness = complete and "complete" or "partial", slots = slots })
end

ns.Capability("equipment", function() return type(GetInventoryItemID) == "function" end)
ns.Observe("equipment", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "PLAYER_EQUIPMENT_CHANGED", "PLAYER_REGEN_ENABLED")
