local _, ns = ...
local section, category = "auctionPosts", "auctions"
local maximumPosts, maximumCopper, timeout = 200, 9007199254740991, 20
local open, pending, hooked = false, nil, {}
local legacyHours = { [1] = 2, [2] = 8, [3] = 24, [120] = 2, [480] = 8, [720] = 12, [1440] = 24, [2880] = 48 }
local modernHours = { [1] = 12, [2] = 24, [3] = 48 }

local function copper(value, minimum)
    return ns.Integer(value, minimum or 0, maximumCopper)
end

local function legacyItem()
    local ok, name, _, count = ns.Call(GetAuctionSellItemInfo)
    local itemId = ns.LinkID(ns.Read(GetAuctionSellItemLink, "string"), "item")
    -- Older clients expose only the name in the sell slot. Use it only if the item cache resolves a link.
    name = ok and ns.Value(name, "string")
    if not itemId and name then
        local resolved, _, link = ns.Call(GetItemInfo, name)
        if resolved then itemId = ns.LinkID(link, "item") end
    end
    return itemId, ns.Integer(count, 1)
end

local function lowestLegacyAsk(itemId)
    local count = ns.Integer(ns.Read(GetNumAuctionItems, "number", "list"), 0) or 0
    local player = ns.Read(UnitName, "string", "player")
    local lowest
    for index = 1, math.min(count, 100) do
        local link = ns.Read(GetAuctionItemLink, "string", "list", index)
        if ns.LinkID(link, "item") == itemId then
            local ok, _, _, quantity, _, _, _, header, _, priceWithoutHeader, priceWithHeader, _, oldOwner, _, owner =
                ns.Call(GetAuctionItemInfo, "list", index)
            if ok then
                -- Classic-era tuples include a level header; older tuples put the minimum bid there.
                local buyout, seller
                if ns.Value(header, "string") then
                    buyout, seller = copper(priceWithHeader, 1), ns.Value(owner, "string")
                elseif ns.Value(header, "number") then
                    buyout, seller = copper(priceWithoutHeader, 1), ns.Value(oldOwner, "string")
                end
                quantity = ns.Integer(quantity, 1)
                if buyout and quantity and seller and player and seller ~= player then
                    local ask = math.ceil(buyout / quantity)
                    lowest = lowest and math.min(lowest, ask) or ask
                end
            end
        end
    end
    return lowest
end

local function modernItem(location)
    local id = ns.Integer(ns.Read(ns.Api(C_Item, "GetItemID"), "number", location), 1)
    if id then return id end
    return ns.LinkID(ns.Read(ns.Api(C_Item, "GetItemLink"), "string", location), "item")
end

local function lowestModernAsk(location, itemId, commodity)
    local queryKey, size, row
    if commodity then
        queryKey = itemId
        size, row = ns.Api(C_AuctionHouse, "GetNumCommoditySearchResults"), ns.Api(C_AuctionHouse, "GetCommoditySearchResultInfo")
    else
        queryKey = ns.Read(ns.Api(C_AuctionHouse, "GetItemKeyFromItem"), "table", location)
        size, row = ns.Api(C_AuctionHouse, "GetNumItemSearchResults"), ns.Api(C_AuctionHouse, "GetItemSearchResultInfo")
    end
    if not queryKey or not row then return end
    local count = ns.Integer(ns.Read(size, "number", queryKey), 0) or 0
    local lowest
    for index = 1, math.min(count, 100) do
        local info = ns.Read(row, "table", queryKey, index)
        if info and ns.Value(info.containsOwnerItem, "boolean") == false then
            local quantity = commodity and 1 or ns.Integer(info.quantity, 1)
            local price = commodity and copper(info.unitPrice, 1) or nil
            if not commodity then price = copper(info.buyoutAmount, 1) end
            if price and quantity then
                local ask = math.ceil(price / quantity)
                lowest = lowest and math.min(lowest, ask) or ask
            end
        end
    end
    return lowest
end

local function begin(client, post, stacks, now, method)
    if pending and now <= pending.untilAt then
        -- A legacy wrapper can call StartAuction before its own post-hook runs. Ignore that second observation.
        if method == "PostAuction" and pending.method == "StartAuction" and pending.untilAt == now + timeout
            and pending.remaining == stacks and pending.post.itemId == post.itemId
            and pending.post.quantity == post.quantity and pending.post.durationHours == post.durationHours
            and pending.post.startCopper == post.startCopper and pending.post.buyoutCopper == post.buyoutCopper then return end
        -- There is no request ID to tell apart two outstanding posts. Never guess which one succeeded.
        pending.post, pending.method = nil, nil
        return
    end
    local attempt = { client = client, post = post, remaining = stacks, untilAt = now + timeout, method = method }
    pending = attempt
    ns.Call(ns.Api(C_Timer, "After"), timeout, function() if pending == attempt then pending = nil end end)
end

local function canCapture()
    return open and ns.character and ns.Enabled(category) and ns.Now()
end

local function legacy(method, minBid, buyout, runTime, stackSize, numStacks)
    local now = canCapture()
    if not now then return end
    local duration = legacyHours[ns.Integer(runTime, 1, 2880) or 0]
    if ns.IsSecret(stackSize) or ns.IsSecret(numStacks) then return end
    local itemId, slotCount = legacyItem()
    local quantity = ns.Integer(stackSize, 1)
    if stackSize == nil then quantity = slotCount end
    local stacks = numStacks == nil and 1 or ns.Integer(numStacks, 1, maximumPosts)
    local start = copper(minBid, 1)
    if not (itemId and duration and quantity and stacks and start) then return end
    local deposit = copper(ns.Read(CalculateAuctionDeposit, "number", runTime, quantity, 1))
    if not deposit and stacks == 1 then deposit = copper(ns.Read(GetAuctionDeposit, "number", runTime, quantity, 1)) end
    begin("legacy", { itemId = itemId, quantity = quantity, durationHours = duration, startCopper = start,
        buyoutCopper = copper(buyout, 1), depositCopper = deposit, lowestAskCopper = lowestLegacyAsk(itemId) }, stacks, now, method)
end

local function modern(commodity, location, runTime, quantity, bid, buyout)
    local now = canCapture()
    local duration = modernHours[ns.Integer(runTime, 1, 3) or 0]
    quantity = ns.Integer(quantity, 1)
    if not (now and duration and quantity and ns.Value(location, "table")) then return end
    local itemId = modernItem(location)
    if not itemId then return end
    local start, price, deposit
    if commodity then
        -- Commodity prices are per unit; post prices are totals for the recorded quantity.
        local unit = copper(bid, 1)
        price = unit and copper(unit * quantity, 1)
        deposit = ns.Read(ns.Api(C_AuctionHouse, "CalculateCommodityDeposit"), "number", itemId, runTime, quantity)
    else
        start, price = copper(bid, 1), copper(buyout, 1)
        deposit = ns.Read(ns.Api(C_AuctionHouse, "CalculateItemDeposit"), "number", location, runTime, quantity)
    end
    if not (start or price) then return end
    begin("modern", { itemId = itemId, quantity = quantity, durationHours = duration, startCopper = start,
        buyoutCopper = price, depositCopper = copper(deposit), lowestAskCopper = lowestModernAsk(location, itemId, commodity) }, 1, now)
end

local function confirm(client)
    if not pending or pending.client ~= client or not pending.post then return end
    local now = canCapture()
    if not now or now > pending.untilAt then pending = nil return end
    local post = {}
    for key, value in pairs(pending.post) do post[key] = value end
    post.postedAt = now
    pending.remaining = pending.remaining - 1
    if pending.remaining == 0 then pending = nil end

    local previous = ns.Value(ns.character.sections[section], "table")
    local old = previous and ns.Value(previous.posts, "table") or {}
    local posts = {}
    for index = math.max(1, #old - maximumPosts + 2), #old do posts[#posts + 1] = old[index] end
    posts[#posts + 1] = post
    ns.SetSection(section, { completeness = "partial", posts = posts }, category, now)
end

local function addHook(namespace, method, capture)
    if hooked[method] then return end
    local callback = function(...) ns.RunObserver(section, capture, ...) end
    if namespace then
        if ns.Api(namespace, method) then hooked[method] = ns.Call(hooksecurefunc, namespace, method, callback) end
    elseif ns.Value(_G[method], "function") then
        hooked[method] = ns.Call(hooksecurefunc, method, callback)
    end
end

local function clear() open, pending = false, nil end
ns.ObserveEvent(section, "AUCTION_HOUSE_SHOW", function()
    open, pending = true, nil
    addHook(nil, "StartAuction", function(...) legacy("StartAuction", ...) end)
    addHook(nil, "PostAuction", function(...) legacy("PostAuction", ...) end)
    addHook(C_AuctionHouse, "PostItem", function(...) modern(false, ...) end)
    addHook(C_AuctionHouse, "PostCommodity", function(...) modern(true, ...) end)
end)
ns.ObserveEvent(section, "AUCTION_HOUSE_CLOSED", clear)
ns.ObserveEvent(section, "PLAYER_ENTERING_WORLD", clear)
ns.ObserveEvent(section, "AUCTION_HOUSE_AUCTION_CREATED", function() confirm("modern") end)
ns.ObserveEvent(section, "UI_ERROR_MESSAGE", function() pending = nil end)
ns.ObserveEvent(section, "CHAT_MSG_SYSTEM", function(message)
    message = ns.Value(message, "string")
    if not pending or not message then return end
    if message == ns.Value(ERR_AUCTION_STARTED, "string") then
        confirm("legacy")
    else
        for key, text in pairs(_G) do
            if type(key) == "string" and key:find("^ERR_AUCTION_") and message == ns.Value(text, "string") then
                pending = nil
                return
            end
        end
    end
end)
ns.Capability(section, function()
    return ns.Value(hooksecurefunc, "function") and (ns.Value(PostAuction, "function") or ns.Value(StartAuction, "function")
        or ns.Api(C_AuctionHouse, "PostItem") or ns.Api(C_AuctionHouse, "PostCommodity"))
end)
