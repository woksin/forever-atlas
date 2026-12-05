local _, ns = ...
local names = {
    { "Auctionator", "Auctionator" }, { "Syndicator", "Syndicator" },
    { "AltsForever", "Alts Forever" }, { "Alts Forever", "Alts Forever" }, { "Alts_Forever", "Alts Forever" },
    { "Postal", "Postal" }, { "EasyMail", "EasyMail" },
    { "Leatrix_Plus", "Leatrix Plus" }, { "Leatrix_Plus_Classic", "Leatrix Plus" },
    { "Scrap", "Scrap" }, { "Vendor", "Vendor" }, { "SellJunk", "SellJunk" },
    { "AutoVendor", "AutoVendor" }, { "AutoRepair", "AutoRepair" },
    { "TipTac", "TipTac" }, { "TinyTooltip", "TinyTooltip" },
}
local loaded = {}
local overlapping = {
    mailCollect = { "Postal", "Leatrix Plus", "EasyMail" },
    vendorJunk = { "Leatrix Plus", "Scrap", "Vendor", "SellJunk", "AutoVendor" },
    vendorRepair = { "Leatrix Plus", "Scrap", "Vendor", "AutoVendor", "AutoRepair" },
    tooltipItemLevel = { "Leatrix Plus", "TipTac", "TinyTooltip" },
}

local function refresh()
    loaded = {}
    local findLoaded = ns.Api(C_AddOns, "IsAddOnLoaded", IsAddOnLoaded)
    for _, name in ipairs(names) do
        if ns.Read(findLoaded, "boolean", name[1]) == true then loaded[name[2]] = true end
    end
end

function ns.TooltipDeferral(module)
    if module == "stock" or module == "crafters" then
        if loaded.Syndicator then return "Syndicator" end
        if loaded["Alts Forever"] then return "Alts Forever" end
    elseif module == "vendor" or module == "market" or module == "de" then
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
