local _, ns = ...
local category = "apiCapabilities"

local function state(value, kind)
    if kind == "count" then return ns.Integer(value, 1) and "answered" or "empty" end
    value = ns.Value(value, kind)
    if value == nil or value == "" or (kind == "table" and next(value) == nil) then return "empty" end
    return "answered"
end

local function sample(api, kind, ...)
    if not ns.Value(api, "function") then return "absent" end
    local ok, value = ns.Call(api, ...)
    return ok and state(value, kind) or "empty"
end

local function record(readings)
    local now = ns.Now()
    if not now or not ns.Enabled(category) then return end
    local before = ns.Value(ns.db[category], "table")
    if before and before.version ~= 1 then return end
    local rows = {}
    for _, row in ipairs(before and before.rows or {}) do
        rows[row.group .. ":" .. row.state] = row
    end
    local changed = false
    for group, result in pairs(readings) do
        local key = group .. ":" .. result
        local previous = rows[key]
        local first, last = previous and previous.firstSeenAt or now, previous and previous.lastSeenAt or now
        if not previous or now < first or now > last then
            rows[key] = { group = group, state = result, firstSeenAt = math.min(now, first), lastSeenAt = math.max(now, last) }
            changed = true
        end
    end
    if not changed then return end
    local ordered = {}
    for _, row in pairs(rows) do ordered[#ordered + 1] = row end
    table.sort(ordered, function(a, b)
        if a.group ~= b.group then return a.group < b.group end
        return a.state < b.state
    end)
    ns.db[category] = { version = 1, rows = ordered }
    ns.Touch()
end

function ns.NoteApiCapability(group, result)
    record({ [group] = result })
end

function ns.NoteApiReply(group, answered)
    if ns.capabilities[group] then ns.NoteApiCapability(group, answered and "answered" or "empty") end
end

local function guildBank()
    return sample(ns.Api(C_GuildBank, "GetNumGuildBankTabs", GetNumGuildBankTabs), "count")
end

local function professions()
    local modern = ns.Api(C_TradeSkillUI, "GetBaseProfessionInfo")
    if modern then return sample(modern, "table") end
    return sample(ns.Api(nil, nil, GetTradeSkillLine) or ns.Api(nil, nil, GetCraftDisplaySkillLine), "string")
end

local function recipes()
    if ns.Api(C_TradeSkillUI, "GetAllRecipeIDs") then return nil end -- Use the existing recipe read.
    return sample(ns.Api(nil, nil, GetNumTradeSkills) or ns.Api(nil, nil, GetNumCrafts), "count")
end

local function worldBuffs()
    local modern = ns.Api(C_UnitAuras, "GetBuffDataByIndex")
    if modern then return sample(modern, "table", "player", 1) end
    return sample(UnitBuff, "string", "player", 1)
end

local function itemCache()
    local api = ns.Api(C_Item, "GetItemInfo", GetItemInfo)
    local id = ns.Integer(ns.Read(GetInventoryItemID, "number", "player", 16), 1)
    if not id then return api and "empty" or "absent" end
    return sample(api, "string", id)
end

local function build()
    if ns.Value(GetBuildInfo, "function") then return sample(GetBuildInfo, "string") end
    if ns.Value(GetRealmName, "function") then return sample(GetRealmName, "string") end
    if ns.Value(GetNormalizedRealmName, "function") then return sample(GetNormalizedRealmName, "string") end
    if ns.Integer(WOW_PROJECT_ID, 1) then return "answered" end
    return sample(ns.Api(C_Seasons, "GetActiveSeason"), "number")
end

-- GetNumCompletedAchievements gives an aggregate count only. Do not enumerate categories, achievements,
-- criteria, points or rewards. A metadata function alone is not evidence that a query works.
local function achievements()
    if ns.Value(GetNumCompletedAchievements, "function") then return sample(GetNumCompletedAchievements, "count") end
    if ns.Api(C_AchievementInfo, "GetAchievementInfo", GetAchievementInfo) or ns.Value(GetCategoryList, "function") then
        return "empty" -- Present, but no usable answer without a content read.
    end
    return "absent"
end

local samples = {
    achievements = achievements,
    guildBank = guildBank,
    honor = function()
        local modern = ns.Value(UnitHonor, "function")
        if modern then return sample(modern, "number", "player") end
        return sample(ns.Api(nil, nil, GetPVPThisWeekStats) or ns.Api(nil, nil, GetPVPLifetimeStats), "number")
    end,
    identity = function() return sample(UnitName, "string", "player") end,
    playerGUID = function() return sample(UnitGUID, "string", "player") end,
    region = function() return sample(GetCurrentRegion, "count") end,
    stats = function() return sample(ns.Api(nil, nil, UnitHealthMax) or ns.Api(nil, nil, UnitStat), "number", "player", 1) end,
    clientBuild = build,
    containers = function() return sample(ns.Api(C_Container, "GetContainerNumSlots", GetContainerNumSlots), "count", 0) end,
    bank = function() return sample(ns.Api(C_Container, "GetContainerNumSlots", GetContainerNumSlots), "count", ns.BagIndex("Bank", BANK_CONTAINER)) end,
    equipment = function() return sample(GetInventoryItemID, "count", "player", 16) end,
    items = itemCache,
    lootLog = function() return sample(GetNumLootItems, "count") end,
    money = function() return sample(GetMoney, "number") end,
    currencies = function() return sample(ns.Api(C_CurrencyInfo, "GetCurrencyListSize", GetCurrencyListSize), "count") end,
    mail = function() return sample(GetInboxNumItems, "count") end,
    auctionInvoices = function() return sample(GetInboxNumItems, "count") end,
    outgoingMail = function() return sample(GetSendMailItem, "string", 1) end,
    auctions = function()
        local modern = ns.Api(C_AuctionHouse, "GetNumOwnedAuctions")
        if modern then return sample(modern, "count") end
        return sample(GetNumAuctionItems, "count", "owner")
    end,
    professions = professions,
    recipes = recipes,
    recipeCooldowns = function()
        if ns.Api(C_TradeSkillUI, "GetRecipeCooldown") then return nil end -- Requires a recipe ID.
        return sample(ns.Api(nil, nil, GetTradeSkillCooldown) or ns.Api(nil, nil, GetCraftCooldown), "number", 1)
    end,
    reputation = function() return sample(ns.Api(C_Reputation, "GetNumFactions", GetNumFactions), "count") end,
    lockouts = function() return sample(GetNumSavedInstances, "count") end,
    instanceEntries = function() return sample(GetInstanceInfo, "string") end,
    worldBuffs = worldBuffs,
    playedTime = function() return sample(UnitXP, "number", "player") end,
    requestTimePlayed = function() if not ns.Value(RequestTimePlayed, "function") then return "absent" end end,
    quests = function() return sample(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "count") end,
    questHistory = function() return nil end, -- Use the existing history read.
    mounts = function() return nil end, -- Use the existing journal read.
    talents = function() return sample(GetNumTalentTabs, "count") end,
    -- No additional progression or achievement content calls: these groups share presence checks and passive replies.
    foreverLegacyChallenges = function() return nil end,
    foreverLegacyPoints = function() return nil end,
    foreverWellRested = function() return nil end,
    foreverLibraryBooks = function() return nil end,
}

local function observerState(group)
    if ns.capabilities[group] == false then return "absent" end
    return samples[group]()
end

ns.ObserveEvent("apiCapabilities", "PLAYER_LOGIN", function()
    if not ns.Enabled(category) then return end
    local readings = {}
    for group in pairs(samples) do readings[group] = observerState(group) end
    record(readings)
end)

local function on(event, ...)
    local groups = { ... }
    ns.ObserveEvent("apiCapabilities", event, function()
        if not ns.Enabled(category) then return end
        local readings = {}
        for _, group in ipairs(groups) do readings[group] = observerState(group) end
        record(readings)
    end)
end

on("GUILDBANKFRAME_OPENED", "guildBank")
on("BANKFRAME_OPENED", "bank")
on("LOOT_OPENED", "lootLog")
on("MAIL_INBOX_UPDATE", "mail", "auctionInvoices")
on("MAIL_SEND_INFO_UPDATE", "outgoingMail")
on("AUCTION_OWNED_LIST_UPDATE", "auctions")
on("OWNED_AUCTIONS_UPDATED", "auctions")
on("TRADE_SKILL_SHOW", "professions", "recipes", "recipeCooldowns")
on("CRAFT_SHOW", "professions", "recipes", "recipeCooldowns")
on("UPDATE_INSTANCE_INFO", "lockouts")
ns.ObserveEvent("apiCapabilities", "TIME_PLAYED_MSG", function(total)
    ns.NoteApiCapability("requestTimePlayed", state(total, "number"))
end)
