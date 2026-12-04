-- Unverified in a live Forever client
local _, ns = ...
local maxSlots = 5000

local function readSlot(containers, bag, slot, location, items)
    local result = containers.GetContainerItemInfo(bag, slot)
    if ns.IsSecret(result) then
        return false
    end
    if result == nil then
        return true -- The container API represents an empty slot as nil.
    end
    if type(result) ~= "table" then
        return false
    end
    local itemId = ns.Integer(result.itemID, 1)
    local quantity = ns.Integer(result.stackCount, 1)
    if not itemId or not quantity then
        return false
    end
    table.insert(items, {
        itemId = itemId,
        location = string.format("%s:%d:%d", location, bag, slot),
        quantity = quantity,
    })
    return true
end

function ns.BagIndex(name, fallback)
    local enums = ns.Value(Enum, "table")
    local indexes = enums and ns.Value(enums.BagIndex, "table")
    return (indexes and ns.Integer(indexes[name], -1)) or ns.Integer(fallback, -1)
end

function ns.ReadContainers(primary, firstBag, lastBag, location)
    local containers = ns.capabilities.containers and ns.Value(C_Container, "table")
    if not primary or not containers or type(containers.GetContainerNumSlots) ~= "function"
        or type(containers.GetContainerItemInfo) ~= "function" then
        return
    end
    local primarySlots = ns.Integer(containers.GetContainerNumSlots(primary), 1)
    if not primarySlots or primarySlots > maxSlots then
        return -- The main container is unavailable, not known empty.
    end
    local items = {}
    local complete = firstBag ~= nil and lastBag ~= nil
    local slotsLeft = maxSlots

    local function readBag(bag, count)
        if not count or count > slotsLeft then
            complete = false
            return
        end
        slotsLeft = slotsLeft - count
        for slot = 1, count do
            if not readSlot(containers, bag, slot, location, items) then
                complete = false
            end
        end
    end

    readBag(primary, primarySlots)
    if complete or (firstBag and lastBag) then
        for bag = firstBag, math.min(lastBag, firstBag + 30) do
            readBag(bag, ns.Integer(containers.GetContainerNumSlots(bag), 0))
        end
        if lastBag > firstBag + 30 then
            complete = false
        end
    end
    return { completeness = complete and "complete" or "partial", items = items }
end

local function capture()
    local backpack = ns.BagIndex("Backpack", BACKPACK_CONTAINER)
    local bagSlots = ns.Integer(NUM_BAG_SLOTS, 0)
    local section = ns.ReadContainers(backpack, 1, bagSlots, "bag")
    if section then
        ns.SetSection("bags", section)
    end
end

ns.Observe(capture, "BAG_UPDATE_DELAYED")
