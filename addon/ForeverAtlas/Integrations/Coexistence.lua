local _, ns = ...
local names = {
    { "Auctionator", "Auctionator" }, { "Syndicator", "Syndicator" },
    { "AltsForever", "Alts Forever" }, { "Alts Forever", "Alts Forever" }, { "Alts_Forever", "Alts Forever" },
}
local loaded = {}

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

ns.On("ADDON_LOADED", refresh)
ns.On("PLAYER_LOGIN", refresh)
