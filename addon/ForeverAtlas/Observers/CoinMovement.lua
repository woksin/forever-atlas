local _, ns = ...
local open = {}
local windows = {
    { "vendor", "MERCHANT_SHOW", "MERCHANT_CLOSED" },
    { "mailbox", "MAIL_SHOW", "MAIL_CLOSED" },
    { "trade", "TRADE_SHOW", "TRADE_CLOSED" },
    { "auctionHouse", "AUCTION_HOUSE_SHOW", "AUCTION_HOUSE_CLOSED" },
    { "questTurnIn", "QUEST_COMPLETE", "QUEST_FINISHED" },
}

local function observe(cause, matchLoot)
    ns.SessionMoney(ns.Enabled("money") and ns.ReadMoney() or nil, cause, matchLoot)
end

function ns.LootHasCompetingWindow()
    return next(open) ~= nil
end

local function track(kind, show, close)
    ns.ObserveEvent("coinMovement", show, function()
        ns.SessionLootCompetingWindow()
        observe()
        open[kind] = true
    end)
    ns.ObserveEvent("coinMovement", close, function() observe(); open[kind] = nil end)
end

for _, window in ipairs(windows) do track(unpack(window)) end
for _, event in ipairs({ "QUEST_DETAIL", "QUEST_PROGRESS", "QUEST_GREETING" }) do
    ns.ObserveEvent("coinMovement", event, function() observe(); open.questTurnIn = nil end)
end
ns.ObserveEvent("coinMovement", "PLAYER_ENTERING_WORLD", function() observe(); open = {} end)
ns.ObserveEvent("coinMovement", "PLAYER_MONEY", function()
    local kind = next(open)
    observe(kind and not next(open, kind) and kind or nil, not kind)
end)
