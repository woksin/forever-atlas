local _, ns = ...

local function enchantId(link)
    local enchant = link:match("|Hitem:%d+:([^:|]*)") or link:match("^item:%d+:([^:|]*)")
    if enchant == "" then return 0 end
    if enchant and enchant:match("^%d+$") then return ns.Integer(tonumber(enchant), 0) end
end

local function equipped(slot, itemId)
    local row = { slot = slot, itemId = itemId }
    local ok, current, maximum = ns.Call(GetInventoryItemDurability, slot)
    if ok then
        maximum = ns.Integer(maximum, 1)
        current = maximum and ns.Integer(current, 0, maximum)
        if current then row.durabilityCurrent, row.durabilityMaximum = current, maximum end
    end
    local link = ns.Read(GetInventoryItemLink, "string", "player", slot)
    if link and ns.LinkID(link, "item") == itemId then
        row.enchantId = enchantId(link)
        row.suffixFree = ns.ItemLinkSuffixFree(link, itemId)
        row.itemLevel = ns.Integer(ns.Read(GetDetailedItemLevelInfo, "number", link), 1)
    end
    return row
end

local function capture()
    local first = ns.Integer(INVSLOT_FIRST_EQUIPPED, 0, 30)
    local last = ns.Integer(INVSLOT_LAST_EQUIPPED, first or 0, 30)
    if not ns.capabilities.equipment or not first or not last then return end
    local slots, emptySlots, complete = {}, {}, true
    for slot = first, last do
        local ok, item = ns.Call(GetInventoryItemID, "player", slot)
        if not ok or ns.IsSecret(item) then
            complete = false
        elseif item == nil then
            emptySlots[#emptySlots + 1] = slot
        else
            local itemId = ns.Integer(item, 1)
            if itemId then slots[#slots + 1] = equipped(slot, itemId) else complete = false end
        end
    end
    ns.SetSection("equipment", { completeness = complete and "complete" or "partial", slots = slots, emptySlots = emptySlots,
        durabilityUnverified = true })
end

ns.Capability("equipment", function() return type(GetInventoryItemID) == "function" end)
ns.Observe("equipment", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "PLAYER_EQUIPMENT_CHANGED", "PLAYER_REGEN_ENABLED",
    "UPDATE_INVENTORY_DURABILITY", "MERCHANT_CLOSED")
