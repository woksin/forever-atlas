local _, ns = ...
local category = "recipeVendorSightings"
local vendorLimit, itemLimit = 16, 128
local openVendor, openPosition

local function npcName()
    return ns.Plain(ns.Read(UnitName, "string", "npc"), 128)
end

local function instantItemInfo()
    return ns.Api(C_Item, "GetItemInfoInstant", GetItemInfoInstant)
end

local function merchantPosition()
    local mapId = ns.Integer(ns.Read(ns.Api(C_Map, "GetBestMapForUnit"), "number", "player"), 1)
    local position = mapId and ns.Read(ns.Api(C_Map, "GetPlayerMapPosition"), "table", mapId, "player")
    if not position then return end
    local read, x, y = ns.Call(position.GetXY, position)
    x, y = ns.Value(x, "number"), ns.Value(y, "number")
    if read and x and y and x >= 0 and x <= 1 and y >= 0 and y <= 1 and (x ~= 0 or y ~= 0) then
        return { mapId = mapId, x = x, y = y }
    end
end

local function readItems(count)
    local instant = instantItemInfo()
    local enums = ns.Value(Enum, "table")
    local classes = enums and ns.Value(enums.ItemClass, "table")
    local recipeClass = ns.Integer(classes and classes.Recipe, 0) or 9 -- Enum.ItemClass.Recipe on Classic.
    local recipes, offers, recipeIds, offerIds = {}, {}, {}, {}
    local unresolvedRecipes, unresolvedOffers = count > 512, count > 512
    for index = 1, math.min(count, 512) do
        local link = ns.Read(GetMerchantItemLink, "string", index)
        local id = ns.LinkID(link, "item") or ns.Integer(ns.Read(GetMerchantItemID, "number", index), 1)
        local class
        if id and #recipes < itemLimit then
            local ok, echoedId, _, _, _, _, itemClass = ns.Call(instant, id)
            class = ok and ns.Integer(echoedId, 1) == id and ns.Integer(itemClass, 0)
            if not class then unresolvedRecipes = true end
        elseif not id then
            unresolvedRecipes, unresolvedOffers = true, true
        end
        local wantRecipe = class == recipeClass and not recipeIds[id]
        local wantOffer = id and #offers < itemLimit and not offerIds[id]
        if wantRecipe or wantOffer then
            -- Classic returns name, texture, total bundle price, bundle quantity, numAvailable,
            -- isPurchasable, isUsable, extendedCost. The live Forever layout is unverified.
            local read, name, _, price, quantity, available, purchasable, _, extended = ns.Call(GetMerchantItemInfo, index)
            price = read and ns.Integer(price, 0)
            local stock = ns.Integer(available, -1)
            local bundle = ns.Integer(quantity, 1)
            local hasExtendedCost = ns.Value(extended, "boolean") == true or ns.Integer(extended, 1, 1) == 1
            if wantRecipe then
                if price then
                    recipes[#recipes + 1] = { itemId = id, name = ns.Plain(name, 192), priceCopper = price,
                        stock = ns.Integer(available, 0), hasExtendedCost = hasExtendedCost, bundleQuantity = bundle }
                    recipeIds[id] = true
                else
                    unresolvedRecipes = true
                end
            end
            if wantOffer then
                local copperOnly = ns.Value(extended, "boolean") == false or ns.Integer(extended, 0, 0) == 0
                local canBuy = ns.Value(purchasable, "boolean")
                if canBuy == nil then
                    local flag = ns.Integer(purchasable, 0, 1)
                    if flag then canBuy = flag == 1 end
                end
                if not price or not bundle or not stock or (not copperOnly and not hasExtendedCost) or canBuy == nil then
                    unresolvedOffers = true
                elseif copperOnly and canBuy then
                    offers[#offers + 1] = { itemId = id, name = ns.Plain(name, 192), priceCopper = price,
                        stock = stock >= 0 and stock or nil, hasExtendedCost = false, bundleQuantity = bundle }
                    offerIds[id] = true
                end
            end
        end
        if #recipes >= itemLimit and #offers >= itemLimit then break end
    end
    -- An unreadable listing is not evidence that a previously seen item was absent.
    return (#recipes > 0 or not unresolvedRecipes) and recipes or nil, (#offers > 0 or not unresolvedOffers) and offers or nil
end

local function updated(previous, vendor, zone, now, items, position)
    if not items then return previous end
    local sightings = { { vendor = vendor, zone = zone, at = now, items = items, position = position } }
    local knownVendor = false
    for _, sighting in ipairs(previous or {}) do
        if type(sighting) == "table" and ns.Integer(sighting.at, 1, now) then
            if sighting.vendor == vendor and sighting.zone == zone then
                knownVendor = true
            elseif #sightings < vendorLimit then
                sightings[#sightings + 1] = sighting
            end
        end
    end
    if #items > 0 or knownVendor then return sightings end
    return previous
end

local function capture()
    if not openVendor or not ns.Enabled(category) or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local vendor = npcName()
    if openVendor ~= vendor then return end
    local now = ns.Now()
    local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 128) or ns.Plain(ns.Read(GetZoneText, "string"), 128)
    local count = ns.Integer(ns.Read(GetMerchantNumItems, "number"), 1)
    if not now or not zone or not count then return end
    local recipes, offers = readItems(count)
    local previous = ns.Value(ns.character.sections[category], "table")
    previous = previous and previous.version == 1 and previous or {}
    local oldVendors, oldMerchants = ns.Value(previous.vendors, "table"), ns.Value(previous.merchants, "table")
    local vendors = updated(oldVendors, vendor, zone, now, recipes, openPosition)
    local merchants = updated(oldMerchants, vendor, zone, now, offers, openPosition)
    if vendors ~= oldVendors or merchants ~= oldMerchants then
        ns.SetSection(category, { version = 1, completeness = "partial", vendors = vendors or {}, merchants = merchants }, nil, now)
    end
end

ns.Capability(category, function()
    return ns.Value(GetMerchantNumItems, "function")
        and (ns.Value(GetMerchantItemLink, "function") or ns.Value(GetMerchantItemID, "function"))
        and ns.Value(GetMerchantItemInfo, "function")
end)
ns.ObserveEvent(category, "MERCHANT_SHOW", function()
    openVendor = ns.Enabled(category) and npcName() or nil
    openPosition = openVendor and merchantPosition() or nil
end)
local function close() openVendor, openPosition = nil, nil end
ns.On("MERCHANT_CLOSED", close)
ns.On("PLAYER_ENTERING_WORLD", close)
ns.Observe(category, capture, "MERCHANT_SHOW", "MERCHANT_UPDATE")
ns.GateScan(category, function() return openVendor ~= nil end, "MERCHANT_CLOSED", "PLAYER_ENTERING_WORLD")
