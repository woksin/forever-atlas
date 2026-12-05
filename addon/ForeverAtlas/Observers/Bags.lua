local _, ns = ...
local maxSlots = 480

local function containerAPIs()
    return ns.Api(C_Container, "GetContainerNumSlots", GetContainerNumSlots),
        ns.Api(C_Container, "GetContainerItemInfo"), ns.Api(nil, nil, GetContainerItemInfo)
end

-- Binding comes only from the `isBound` field of C_Container.GetContainerItemInfo. A client without that API, or one
-- that leaves the field out or hides it, yields nil (unknown), never false. The legacy GetContainerItemInfo has no
-- binding return, and no tooltip is scanned as a fallback: that is one hidden tooltip per slot on every bag update,
-- reads localized text, and needs a different call for the main bank container. See ADR 0128.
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
    return (indexes and ns.Integer(indexes[name], -1, 99)) or ns.Integer(fallback, -1, 99)
end

function ns.ReadContainers(primary, first, last, location)
    local count, modern, legacy = containerAPIs()
    if primary == nil or not count or not (modern or legacy) then return end
    local mainSlots = ns.Integer(ns.Read(count, "number", primary), 1)
    if not mainSlots then return end -- An inaccessible main container is not known empty.
    local items, slotsLeft = {}, maxSlots
    local linkApi = ns.Api(C_Container, "GetContainerItemLink", GetContainerItemLink)
    local complete = first ~= nil and last ~= nil
    local function readBag(bag, slots)
        if not slots then complete = false; return end
        if slots > slotsLeft then complete = false end
        for slot = 1, math.min(slots, slotsLeft) do
            local empty, itemId, quantity, link, bound = readSlot(modern, legacy, bag, slot)
            if itemId and quantity then
                link = ns.Value(link, "string") or ns.Read(linkApi, "string", bag, slot)
                items[#items + 1] = { itemId = itemId, quantity = quantity, location = string.format("%s:%d:%d", location, bag, slot),
                    suffixFree = ns.ItemLinkSuffixFree(link, itemId), bound = bound }
            elseif not empty then
                complete = false
            end
        end
        slotsLeft = math.max(0, slotsLeft - slots)
    end
    readBag(primary, mainSlots)
    if first and last then
        for bag = first, last do readBag(bag, ns.Integer(ns.Read(count, "number", bag), 0)) end
    end
    return { completeness = complete and "complete" or "partial", items = items }
end

function ns.ReadBags()
    local backpack = ns.BagIndex("Backpack", BACKPACK_CONTAINER)
    local count = ns.Integer(NUM_TOTAL_EQUIPPED_BAG_SLOTS, 0, 12) or ns.Integer(NUM_BAG_SLOTS, 0, 12)
    return ns.ReadContainers(backpack, 1, count, "bag")
end

function ns.ReadBagSlot(bag, slot)
    local _, modern, legacy = containerAPIs()
    local _, itemId, quantity = readSlot(modern, legacy, bag, slot)
    return itemId, quantity
end

function ns.CaptureBags()
    local section = ns.ReadBags()
    if section then ns.SetSection("bags", section)
    elseif ns.SessionObservation then ns.SessionObservation("bags") end
end

ns.Capability("containers", function()
    local count, modern, legacy = containerAPIs()
    return count and (modern or legacy)
end)
ns.Observe("bags", ns.CaptureBags, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "BAG_UPDATE", "BAG_UPDATE_DELAYED", "PLAYER_REGEN_ENABLED")
