local _, ns = ...
local open = false
local source

local function clear() open, source = false, nil end
ns.ObserveEvent("auctions", "AUCTION_HOUSE_SHOW", function() open, source = true, nil end)
ns.ObserveEvent("auctions", "AUCTION_HOUSE_CLOSED", clear)
ns.ObserveEvent("auctions", "PLAYER_ENTERING_WORLD", clear)
ns.ObserveEvent("auctions", "OWNED_AUCTIONS_UPDATED", function() if open then source = "modern" end end)
ns.ObserveEvent("auctions", "AUCTION_OWNED_LIST_UPDATE", function() if open then source = "legacy" end end)

local function modernAPIs()
    return ns.Api(C_AuctionHouse, "GetNumOwnedAuctions"), ns.Api(C_AuctionHouse, "GetOwnedAuctionInfo")
end

local function modernRow(index, row)
    local info = ns.Read(row, "table", index)
    local key = info and ns.Value(info.itemKey, "table")
    if key then
        return ns.Integer(key.itemID, 1), ns.Integer(info.quantity, 1), ns.Integer(info.auctionID, 1, 9007199254740991),
            ns.Integer(info.buyoutAmount, 1, 9007199254740991), ns.Integer(info.timeLeftSeconds, 0)
    end
end

local function legacyRow(index)
    local ok, _, _, count = ns.Call(GetAuctionItemInfo, "owner", index)
    if ok then
        return ns.LinkID(ns.Read(GetAuctionItemLink, "string", "owner", index), "item"), ns.Integer(count, 1)
    end
end

local function capture()
    if not open or not source then return end
    local count, readRow
    if source == "modern" then
        local size, row = modernAPIs()
        if not row then return end
        count = ns.Integer(ns.Read(size, "number"), 0)
        readRow = function(index) return modernRow(index, row) end
    else
        count = ns.Integer(ns.Read(GetNumAuctionItems, "number", "owner"), 0)
        readRow = legacyRow
    end
    if not count then return end
    local listings, complete = {}, source == "modern" and count <= 150
    for index = 1, math.min(count, 150) do
        local itemId, quantity, auctionId, buyoutCopper, seconds = readRow(index)
        if itemId and quantity then
            local now = ns.Now()
            listings[#listings + 1] = { itemId = itemId, quantity = quantity, auctionId = auctionId,
                buyoutCopper = buyoutCopper, expiresAt = now and seconds and now + seconds }
        else
            complete = false
        end
    end
    ns.SetSection("auctions", { completeness = complete and "complete" or "partial", listings = listings })
end

ns.Capability("auctions", function()
    local size, row = modernAPIs()
    return (size and row) or (type(GetNumAuctionItems) == "function" and type(GetAuctionItemInfo) == "function"
        and type(GetAuctionItemLink) == "function")
end)
ns.Observe("auctions", capture, "OWNED_AUCTIONS_UPDATED", "AUCTION_OWNED_LIST_UPDATE")
ns.GateScan("auctions", function() return open and source ~= nil end, "AUCTION_HOUSE_CLOSED", "PLAYER_ENTERING_WORLD")
