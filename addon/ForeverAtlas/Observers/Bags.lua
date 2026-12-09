local _, ns = ...
local maxSlots = 480

local function containerAPIs()
    return ns.Api(C_Container, "GetContainerNumSlots", GetContainerNumSlots),
        ns.Api(C_Container, "GetContainerItemInfo"), ns.Api(nil, nil, GetContainerItemInfo)
end

-- The modern slot reports an actual bound flag; its absence (including legacy returns) is not false.
-- Bag snapshots can also read binding kind and group-loot evidence from the slot tooltip, not item templates.
local function readSlot(modern, legacy, bag, slot)
    if modern then
        local ok, info = ns.Call(modern, bag, slot)
        if not ok or ns.IsSecret(info) then return false end
        if info == nil then return true end
        info = ns.Value(info, "table")
        if info then
            return false, ns.Integer(info.itemID, 1), ns.Integer(info.stackCount, 1), info.hyperlink, ns.Value(info.isBound, "boolean")
        end
        return false
    end
    local ok, texture, quantity, _, _, _, link, _, _, itemID = ns.Call(legacy, bag, slot)
    if not ok or ns.IsSecret(texture) or ns.IsSecret(quantity) or ns.IsSecret(itemID) or ns.IsSecret(link) then return false end
    if texture == nil and itemID == nil and link == nil and (quantity == nil or quantity == 0) then return true end
    return false, ns.Integer(itemID, 1) or ns.LinkID(link, "item"), ns.Integer(quantity, 1), link
end

function ns.BagIndex(name, fallback)
    local enums = ns.Value(Enum, "table")
    local indexes = enums and ns.Value(enums.BagIndex, "table")
    local minimum = name == "Keyring" and -2 or -1
    return (indexes and ns.Integer(indexes[name], minimum, 99)) or ns.Integer(fallback, minimum, 99)
end

local function bagInfo(bag, bankBag)
    local toSlot = ns.Api(C_Container, "ContainerIDToInventoryID", ContainerIDToInventoryID)
    local inventorySlot = ns.Integer(ns.Read(toSlot, "number", bag), 1)
    if not inventorySlot and bankBag then
        inventorySlot = ns.Integer(ns.Read(ns.Api(nil, nil, BankButtonIDToInvSlotID), "number", bankBag), 1)
    end
    if not inventorySlot then return end

    local itemId = ns.Integer(ns.Read(ns.Api(nil, nil, GetInventoryItemID), "number", "player", inventorySlot), 1)
    if not itemId then return end
    local ok, echoedId, _, _, _, _, classId, subclass = ns.Call(ns.Api(C_Item, "GetItemInfoInstant", GetItemInfoInstant), itemId)
    if ok and ns.Integer(echoedId, 1) == itemId and ns.Integer(classId, 0) == 1 then
        return itemId, ns.Integer(subclass, 0, 255)
    end
    return itemId
end

-- Keyring slot evidence does not add keyring items to the holdings used by mail and vendor advice.
local function keyringCapacity(count, freeApi)
    local id = ns.BagIndex("Keyring", KEYRING_CONTAINER)
    if id and id ~= -2 then return nil, false end
    local slots = ns.Integer(ns.Read(count, "number", -2), 0, maxSlots)
    if not slots then return nil, not id end
    if slots == 0 then return nil, true end
    local ok, free, family = ns.Call(freeApi, -2)
    return { id = -2, slots = slots, freeSlots = ok and ns.Integer(free, 0, slots) or nil,
        bagFamily = ok and ns.Integer(family, 0, 4294967295) or nil }, true
end

local function capacityRow(bag, slots, free, location, first, freeApi)
    -- The second return is the client bag-family mask (0 means unrestricted). Its Forever shape is unverified.
    local ok, reportedFree, family = ns.Call(freeApi, bag)
    local row = { id = bag, slots = slots, freeSlots = free or (ok and ns.Integer(reportedFree, 0, slots) or nil),
        bagFamily = slots > 0 and ok and ns.Integer(family, 0, 4294967295) or nil }
    if bag > 0 and slots > 0 then
        row.bagItemId, row.bagSubclass = bagInfo(bag, location == "bank" and bag - first + 1 or nil)
    end
    return row
end

function ns.ReadContainers(primary, first, last, location, observeCapacity, readAt)
    local count, modern, legacy = containerAPIs()
    if primary == nil or not count or not (modern or legacy) then return end
    local mainSlots = ns.Integer(ns.Read(count, "number", primary), 1)
    if not mainSlots then return end -- An inaccessible main container is not known empty.
    local items, containers, slotsLeft = {}, {}, maxSlots
    local readBinding = readAt and location == "bag" and ns.BagBindingReader(readAt)
    local linkApi = ns.Api(C_Container, "GetContainerItemLink", GetContainerItemLink)
    local freeApi = observeCapacity and ns.Api(C_Container, "GetContainerNumFreeSlots", GetContainerNumFreeSlots)
    local priceAPI = observeCapacity and ns.Enabled("items") and ns.Api(C_Item, "GetItemInfo", GetItemInfo)
    local isCached = priceAPI and ns.Api(C_Item, "IsItemDataCachedByID", nil)
    local prices = {}
    local function sellPrice(link, id)
        if not priceAPI then return end
        local key = ns.LinkID(link, "item") == id and link or id
        if prices[key] == nil then
            prices[key] = false
            if not isCached or ns.Read(isCached, "boolean", id) == true then
                local ok, _, _, _, _, _, _, _, _, _, _, sell = ns.Call(priceAPI, key)
                prices[key] = (ok and ns.Integer(sell, 0, 9007199254740991)) or false
            end
        end
        return prices[key] or nil
    end
    local complete = first ~= nil and last ~= nil
    local isBank = location == "bank"
    local main, low, high = isBank and -1 or 0, isBank and 5 or 1, isBank and 11 or 4
    local capacityComplete = primary == main and first == low and last == high
    local function readBag(bag, slots)
        local inScope = bag == main or (bag >= low and bag <= high)
        if not slots then
            complete = false
            if inScope then capacityComplete = false end
            return
        end
        local free = slots <= slotsLeft and 0 or nil
        if free == nil then complete = false end
        for slot = 1, math.min(slots, slotsLeft) do
            local empty, itemId, quantity, link, bound = readSlot(modern, legacy, bag, slot)
            if itemId and quantity then
                link = ns.Value(link, "string") or ns.Read(linkApi, "string", bag, slot)
                local binding, groupLoot, tradeWindow
                if readBinding then binding, groupLoot, tradeWindow = readBinding(bag, slot, itemId) end
                if binding == "account" or binding == "soulbound" or groupLoot then bound = true end
                items[#items + 1] = { itemId = itemId, quantity = quantity, location = string.format("%s:%d:%d", location, bag, slot),
                    suffixFree = ns.ItemLinkSuffixFree(link, itemId), bound = bound, binding = binding, tradeWindow = tradeWindow,
                    vendorSellCopper = sellPrice(link, itemId) }
            elseif empty then
                if free ~= nil then free = free + 1 end
            else
                complete, free = false, nil
            end
        end
        slotsLeft = math.max(0, slotsLeft - slots)
        if observeCapacity and inScope then
            if slots <= maxSlots then
                containers[#containers + 1] = capacityRow(bag, slots, free, location, first, freeApi)
            else
                capacityComplete = false
            end
        end
    end
    readBag(primary, mainSlots)
    if first and last then
        for bag = first, last do readBag(bag, ns.Integer(ns.Read(count, "number", bag), 0)) end
    end
    if observeCapacity and not isBank then
        local keyring, known = keyringCapacity(count, freeApi)
        if keyring then containers[#containers + 1] = keyring end
        capacityComplete = capacityComplete and known
    end
    local section = { completeness = complete and "complete" or "partial", items = items }
    if observeCapacity then
        section.version = 2
        if priceAPI then section.vendorPricesUnverified = true end
        if #containers > 0 then section.capacity = { complete = capacityComplete, containers = containers } end
    end
    return section
end

function ns.ReadBags(observeCapacity, readAt)
    local backpack = ns.BagIndex("Backpack", BACKPACK_CONTAINER) or (observeCapacity and 0 or nil)
    local count = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS, 0, 12) or ns.Integer(NUM_BAG_SLOTS, 0, 12) or (observeCapacity and 4 or nil)
    return ns.ReadContainers(backpack, 1, count, "bag", observeCapacity, readAt)
end

function ns.ReadBagSlot(bag, slot)
    local _, modern, legacy = containerAPIs()
    local _, itemId, quantity = readSlot(modern, legacy, bag, slot)
    return itemId, quantity
end

function ns.CaptureBags()
    local now = ns.Now()
    local section = ns.ReadBags(true, now)
    if section then ns.SetSection("bags", section, nil, now)
    elseif ns.SessionObservation then ns.SessionObservation("bags") end
end

ns.Capability("containers", function()
    local count, modern, legacy = containerAPIs()
    return count and (modern or legacy)
end)
ns.Observe("bags", ns.CaptureBags, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "BAG_UPDATE", "BAG_UPDATE_DELAYED", "PLAYER_REGEN_ENABLED")
