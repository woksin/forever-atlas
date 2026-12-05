local _, ns = ...
local category = "foreverProgression"
local challengeLimit = 512
local legacyCurrencyId = 4225
local wellRestedNode = 110301
-- Quest IDs corroborated by Books on Map Forever and Library Books Tracker (ADR 0109).
local bookQuests = {
    78124, 78127, 78142, 78143, 78144, 78145, 78146, 78147, 78148, 78149,
    79091, 79092, 79093, 79094, 79095, 79096, 79097, 79535,
    79947, 79948, 79949, 79950, 79951, 79952, 81947, 81949, 81952, 81953, 81954, 81955, 81956,
    84395, 84396, 84397, 84398, 84399, 84400, 84401, 84402,
}

local function legacyConstants()
    local constants = ns.Value(Constants, "table")
    local legacy = constants and ns.Value(constants.LegacyConsts, "table")
    if legacy and ns.Integer(legacy.LEGACY_POINTS_TRAIT_CURRENCY_ID, 1) == legacyCurrencyId then return legacy end
end

local function save(fields)
    if not ns.character then return end
    local old = ns.character.sections[category]
    if old and old.version ~= 1 then return end
    local section = { version = 1, completeness = "partial" }
    if old then
        section.legacyPoints, section.wellRested = old.legacyPoints, old.wellRested
        section.challenges, section.libraryBooks = old.challenges, old.libraryBooks
    end
    for key, value in pairs(fields) do section[key] = value end
    ns.SetSection(category, section)
end

local function readPoints(config, tree, now)
    local currencies = ns.Read(ns.Api(C_Traits, "GetTreeCurrencyInfo"), "table", config, tree, true)
    if not currencies then return end
    for index = 1, math.min(#currencies, 16) do
        local row = ns.Value(currencies[index], "table")
        if row and ns.Integer(row.traitCurrencyID, 1) == legacyCurrencyId then
            local unspent, spent = ns.Integer(row.quantity, 0), ns.Integer(row.spent, 0)
            if unspent and spent and unspent + spent <= 2147483647 then
                return { pool = unspent + spent, spent = spent, observedAt = now }
            end
        end
    end
end

local function captureTraits()
    local legacy, now = legacyConstants(), ns.Now()
    if not legacy or not now or not ns.LiveCharacterKey() then return end
    local tree = ns.Integer(legacy.LEGACY_TREE_ADVENTURE_ID, 1)
    if not tree then return end
    local config = ns.Integer(ns.Read(ns.Api(C_Traits, "GetConfigIDByTreeID"), "number", tree), 1)
    if not config then
        ns.NoteApiReply("foreverLegacyPoints", false)
        ns.NoteApiReply("foreverWellRested", false)
        return
    end
    local points = readPoints(config, tree, now)
    local node = ns.Read(ns.Api(C_Traits, "GetNodeInfo"), "table", config, wellRestedNode)
    local rank = node and ns.Integer(node.ID, 1) == wellRestedNode and ns.Integer(node.currentRank, 0, 5)
    ns.NoteApiReply("foreverLegacyPoints", points ~= nil)
    ns.NoteApiReply("foreverWellRested", type(rank) == "number")
    if points or rank then
        save({ legacyPoints = points, wellRested = rank and { rank = rank, observedAt = now } or nil })
    end
end

local function challengeAt(categoryId, index, rewardApi)
    local ok, id, name, _, _, _, _, _, _, _, _, _, _, complete = ns.Call(GetAchievementInfo, categoryId, index)
    id, complete = ns.Integer(id, 1), ns.Value(complete, "boolean")
    if not ok or not id or complete == nil then return end
    local reward = ns.Integer(ns.Read(rewardApi, "number", legacyCurrencyId, id), 1)
    if reward then return { achievementId = id, title = ns.Plain(name, 128), completed = complete, rewardPoints = reward } end
end

local function readChallenges(rewardApi)
    local categories = ns.Read(GetCategoryList, "table")
    if not categories then return end
    local rows, seen, remaining = {}, {}, 2048
    for offset = 1, math.min(#categories, 128) do
        local id = ns.Integer(categories[offset], 1)
        local count = id and ns.Integer(ns.Read(GetCategoryNumAchievements, "number", id), 0) or 0
        for index = 1, math.min(count, remaining) do
            remaining = remaining - 1
            local row = challengeAt(id, index, rewardApi)
            if row and not seen[row.achievementId] then
                seen[row.achievementId] = true
                rows[#rows + 1] = row
            end
            if #rows == challengeLimit then return rows end
        end
        if remaining == 0 then break end
    end
    return rows
end

local function captureChallenges()
    local now = ns.Now()
    local rewardApi = ns.Api(C_Traits, "GetTraitCurrencyForAchievement")
    if not now or not rewardApi or not legacyConstants() or not ns.LiveCharacterKey() then return end
    local rows = readChallenges(rewardApi)
    ns.NoteApiReply("foreverLegacyChallenges", rows ~= nil and #rows > 0)
    if rows and #rows > 0 then save({ challenges = { rows = rows, observedAt = now } }) end
end

local function bookCompletionApi()
    return ns.Api(C_QuestLog, "IsQuestFlaggedCompleted", IsQuestFlaggedCompleted)
end

local function captureBooks()
    local now, completed = ns.Now(), bookCompletionApi()
    if not now or not completed or not legacyConstants() or not ns.LiveCharacterKey() then return end
    local rows = {}
    local answered = false
    for _, id in ipairs(bookQuests) do
        local complete = ns.Read(completed, "boolean", id)
        if complete ~= nil then answered = true end
        if complete == true then rows[#rows + 1] = { questId = id } end
    end
    ns.NoteApiReply("foreverLibraryBooks", answered)
    if #rows > 0 then save({ libraryBooks = { rows = rows, observedAt = now } }) end
end

ns.Capability("foreverLegacyPoints", function()
    return legacyConstants() and ns.Api(C_Traits, "GetConfigIDByTreeID") and ns.Api(C_Traits, "GetTreeCurrencyInfo")
end)
ns.Capability("foreverWellRested", function()
    return legacyConstants() and ns.Api(C_Traits, "GetConfigIDByTreeID") and ns.Api(C_Traits, "GetNodeInfo")
end)
ns.Capability("foreverLegacyChallenges", function()
    return legacyConstants() and ns.Api(C_Traits, "GetTraitCurrencyForAchievement") and ns.Value(GetCategoryList, "function")
        and ns.Value(GetCategoryNumAchievements, "function") and ns.Value(GetAchievementInfo, "function")
end)
ns.Capability("foreverLibraryBooks", function() return legacyConstants() and bookCompletionApi() end)
ns.ObserveAs("legacyPoints", category, captureTraits, "PLAYER_ENTERING_WORLD", "TRAIT_CONFIG_UPDATED", "TRAIT_TREE_CURRENCY_INFO_UPDATED")
ns.ObserveAs("legacyChallenges", category, captureChallenges, "PLAYER_ENTERING_WORLD", "RECEIVED_ACHIEVEMENT_LIST", "ACHIEVEMENT_EARNED")
ns.ObserveAs("libraryBooks", category, captureBooks, "PLAYER_ENTERING_WORLD")
ns.ObserveEvent("libraryBooks", "QUEST_TURNED_IN", function(questId)
    questId = ns.Integer(questId, 1)
    for _, id in ipairs(bookQuests) do
        if questId == id then
            -- The completion query can lag behind the turn-in event.
            local function refresh() ns.QueueCategory(category) end
            if not ns.Call(ns.Api(C_Timer, "After"), 1, function() ns.RunObserver("libraryBooks", refresh) end) then refresh() end
            return
        end
    end
end)
