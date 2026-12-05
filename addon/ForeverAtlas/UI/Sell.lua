local _, ns = ...
local L = ns.L
local currentPage = 1
local pageSize = 12

local function changePage(nextPage)
    currentPage = nextPage
    ns.RefreshUI(true)
end

ns.On("BAG_UPDATE_DELAYED", function()
    if ns.Showing("sell") then ns.RefreshUI() end
end)

function ns.Panels.sell(view)
    local advice = ns.CachedSell()
    if not advice then
        view.Secondary(L.sellUnavailable)
        return
    end
    view.Title(string.format(L.sellCachedAt, ns.AgendaTime(advice.generatedAt)))
    view.Secondary(L.sellCacheNotice)
    local count = #advice.items
    if count == 0 then view.Text(advice.schema == 2 and L.sellEmptyV2 or L.sellEmpty) end
    if currentPage > 1 then view.Action(L.sellPrevious, function() changePage(currentPage - 1) end) end
    for index = (currentPage - 1) * pageSize + 1, math.min(count, currentPage * pageSize) do
        local row = advice.items[index]
        local label
        if row.action == "keep" then
            label = string.format(L.sellKeep, row.name, row.quantity, row.reason)
        else
            label = string.format(row.action == "post" and L.sellPost or L.sellVendor, row.name, row.quantity, row.unitCopper)
        end
        local bags = ns.SellBagCount(row.itemId)
        if bags and bags > 0 then
            view.Satisfied(label)
            view.Secondary(string.format(L.sellInBags, bags))
        else
            view.Text(label)
            view.Secondary(bags == 0 and L.sellAbsent or L.sellBagsUnavailable)
        end
        if row.reasonCode then view.Secondary(L.sellReasons[row.reasonCode]) end
    end
    if count > currentPage * pageSize then view.Action(L.sellNext, function() changePage(currentPage + 1) end) end
    return true
end
