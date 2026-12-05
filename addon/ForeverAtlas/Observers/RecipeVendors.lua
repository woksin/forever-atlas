local _, ns = ...
local category = "recipeVendorSightings"
local vendorLimit, itemLimit = 16, 128
local openVendor

local function npcName()
    return ns.Plain(ns.Read(UnitName, "string", "npc"), 128)
end

local function instantItemInfo()
    return ns.Api(C_Item, "GetItemInfoInstant", GetItemInfoInstant)
end

local function readItems(count)
    local instant = instantItemInfo()
    local enums = ns.Value(Enum, "table")
    local classes = enums and ns.Value(enums.ItemClass, "table")
    local recipeClass = ns.Integer(classes and classes.Recipe, 0) or 9 -- Enum.ItemClass.Recipe on Classic.
    local items, seen = {}, {}
    local unresolved = count > 512
    for index = 1, math.min(count, 512) do
        local link = ns.Read(GetMerchantItemLink, "string", index)
        local id = ns.LinkID(link, "item") or ns.Integer(ns.Read(GetMerchantItemID, "number", index), 1)
        local class
        if id then
            local ok, echoedId, _, _, _, _, itemClass = ns.Call(instant, id)
            class = ok and ns.Integer(echoedId, 1) == id and ns.Integer(itemClass, 0)
        end
        if not class then unresolved = true end
        if class == recipeClass and not seen[id] then
            -- Classic returns name, texture, price, quantity, numAvailable, isPurchasable, isUsable, extendedCost.
            local read, name, _, price, _, available, _, _, extended = ns.Call(GetMerchantItemInfo, index)
            price = read and ns.Integer(price, 0)
            if price then
                items[#items + 1] = { itemId = id, name = ns.Plain(name, 192), priceCopper = price,
                    stock = ns.Integer(available, 0), hasExtendedCost = ns.Value(extended, "boolean") == true or ns.Integer(extended, 1, 1) == 1 }
                seen[id] = true
                if #items >= itemLimit then break end
            else
                unresolved = true
            end
        end
    end
    -- An unreadable listing is not evidence that a previously seen item was absent.
    if #items > 0 or not unresolved then return items end
end

local function capture()
    if not openVendor or not ns.Enabled(category) or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local vendor = npcName()
    if openVendor ~= vendor then return end
    local now = ns.Now()
    local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 128) or ns.Plain(ns.Read(GetZoneText, "string"), 128)
    local count = ns.Integer(ns.Read(GetMerchantNumItems, "number"), 1)
    local items = count and readItems(count)
    if not now or not zone or not items then return end
    local previous = ns.character.sections[category]
    local sightings = { { vendor = vendor, zone = zone, at = now, items = items } }
    local knownVendor = false
    if type(previous) == "table" and previous.version == 1 then
        for _, sighting in ipairs(ns.Value(previous.vendors, "table") or {}) do
            if type(sighting) == "table" and ns.Integer(sighting.at, 1, now) then
                if sighting.vendor == vendor and sighting.zone == zone then
                    knownVendor = true
                elseif #sightings < vendorLimit then
                    sightings[#sightings + 1] = sighting
                end
            end
        end
    end
    -- Do not fill recipe history with merchants that never had any observed recipes.
    if #items > 0 or knownVendor then
        ns.SetSection(category, { version = 1, completeness = "partial", vendors = sightings }, nil, now)
    end
end

ns.Capability(category, function()
    return instantItemInfo() and ns.Value(GetMerchantNumItems, "function")
        and (ns.Value(GetMerchantItemLink, "function") or ns.Value(GetMerchantItemID, "function"))
        and ns.Value(GetMerchantItemInfo, "function")
end)
ns.ObserveEvent(category, "MERCHANT_SHOW", function()
    openVendor = ns.Enabled(category) and npcName() or nil
    capture()
end)
ns.ObserveEvent(category, "MERCHANT_UPDATE", capture)
ns.On("MERCHANT_CLOSED", function() openVendor = nil end)
ns.On("PLAYER_ENTERING_WORLD", function() openVendor = nil end)
