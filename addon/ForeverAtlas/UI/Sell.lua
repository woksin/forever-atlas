local _, ns = ...
local L = ns.L
local currentPage, hintPage = 1, 1
local pageSize = 12
local renderedAdvice, renderedHints

local function changePage(nextPage)
    currentPage = nextPage
    ns.RefreshUI(true)
end

ns.On("BAG_UPDATE_DELAYED", function()
    if ns.Showing("sell") then ns.RefreshUI() end
end)

local function renderHints(view, cache)
    local strings = L.sellHints
    view.Title(strings.title)
    view.Secondary(strings.notice)
    if not cache or #cache.items == 0 then
        view.Secondary(strings.unknown)
        return
    end
    if hintPage > 1 then view.Action(strings.previous, function() hintPage = hintPage - 1; ns.RefreshUI(true) end) end
    for index = (hintPage - 1) * pageSize + 1, math.min(#cache.items, hintPage * pageSize) do
        local row = cache.items[index]
        view.Text(ns.ItemName(row.itemId) or string.format(strings.item, row.itemId))
        view.Secondary(ns.SellHintLine(row, cache.generatedAt))
    end
    if #cache.items > hintPage * pageSize then
        view.Action(strings.next, function() hintPage = hintPage + 1; ns.RefreshUI(true) end)
    end
end

local function renderAdvice(view, advice)
    if not advice then
        view.Secondary(L.sellUnavailable)
        return
    end
    view.Title(string.format(L.sellCachedAt, ns.AgendaTime(advice.generatedAt)))
    view.Secondary(L.sellCacheNotice)
    local count = #advice.items
    if count == 0 then view.Text(advice.schema >= 2 and L.sellEmptyV2 or L.sellEmpty) end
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
end

function ns.SellCachesCurrent()
    return renderedAdvice == ns.CachedSell() and renderedHints == ns.CachedSellHints()
end

function ns.Panels.sell(view)
    renderedAdvice, renderedHints = ns.CachedSell(), ns.CachedSellHints()
    renderAdvice(view, renderedAdvice)
    renderHints(view, renderedHints)
    return renderedAdvice ~= nil or renderedHints ~= nil
end
