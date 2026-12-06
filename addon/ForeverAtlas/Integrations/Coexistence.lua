local _, ns = ...
local names = {
    { "Auctionator", "Auctionator" }, { "Syndicator", "Syndicator" },
    { "AltsForever", "Alts Forever" }, { "Alts Forever", "Alts Forever" }, { "Alts_Forever", "Alts Forever" },
    { "BagSync", "BagSync" }, { "Altoholic", "Altoholic" }, { "Altoholic_Forever", "Altoholic" },
    { "DataStore", "DataStore" }, { "DataStore_Containers", "DataStore" },
    { "DataStore_Mails", "DataStore" }, { "DataStore_Auctions", "DataStore" },
    { "ArkInventory", "ArkInventory" }, { "Bagnon", "Bagnon" }, { "BagBrother", "Bagnon" },
    -- QoL folder names below are all unverified on Forever (B-007); use only exact names.
    { "Postal", "Postal" }, { "EasyMail", "EasyMail" },
    { "Leatrix_Plus", "Leatrix Plus" }, { "Leatrix_Plus_Classic", "Leatrix Plus" },
    { "Scrap", "Scrap" }, { "Vendor", "Vendor" }, { "SellJunk", "SellJunk" },
    { "AutoVendor", "AutoVendor" }, { "AutoRepair", "AutoRepair" }, { "Dejunk", "Dejunk" },
    { "QuestReward", "QuestReward" },
    { "TipTac", "TipTac" }, { "TinyTooltip", "TinyTooltip" }, { "TipTacReborn", "TipTac Reborn" },
    { "Bagnon_ItemLevel", "Bagnon ItemLevel" }, { "SpecBisTooltip", "SpecBisTooltip" },
}
local loaded = {}
local altHoldings = { "Syndicator", "Alts Forever", "BagSync", "Altoholic", "DataStore", "ArkInventory", "Bagnon" }
local overlapping = {
    mailSummary = { "Postal", "Leatrix Plus", "EasyMail" },
    vendorJunk = { "Leatrix Plus", "Scrap", "Vendor", "SellJunk", "AutoVendor", "Dejunk" },
    vendorRepair = { "Leatrix Plus", "Scrap", "Vendor", "AutoVendor", "AutoRepair" },
    questRewards = { "QuestReward" },
    tooltipItemLevel = { "Leatrix Plus", "TipTac", "TinyTooltip", "TipTac Reborn", "Bagnon ItemLevel", "SpecBisTooltip" },
}

local function refresh()
    loaded = {}
    local findLoaded = ns.Api(C_AddOns, "IsAddOnLoaded", IsAddOnLoaded)
    for _, name in ipairs(names) do
        local ok, value = ns.Call(findLoaded, name[1])
        if ok and not ns.IsSecret(value) and (value == true or value == 1) then loaded[name[2]] = true end
    end
end

function ns.TooltipDeferral(module)
    if module == "stock" or module == "crafters" then
        if loaded.Syndicator then return "Syndicator" end
        if loaded["Alts Forever"] then return "Alts Forever" end
    elseif module == "itemNeeds" or module == "targets" then
        -- Conservatively defer to known planning/alt tooltip providers; Forever folder names are unverified.
        if loaded["Alts Forever"] then return "Alts Forever" end
        if loaded.Altoholic then return "Altoholic" end
    elseif module == "alsoOn" then
        for _, name in ipairs(altHoldings) do
            if loaded[name] then return name end
        end
    elseif module == "vendor" or module == "market" or module == "de" or module == "tooltipPrices" then
        if loaded.Auctionator then return "Auctionator" end
    end
end

function ns.QolDeferral(feature)
    for _, name in ipairs(overlapping[feature]) do
        if loaded[name] then return name end
    end
end

function ns.QolEnabled(feature)
    return ns.db and ns.db.settings[feature] == true and not ns.QolDeferral(feature)
end

ns.On("ADDON_LOADED", refresh)
ns.On("PLAYER_LOGIN", refresh)
