local _, ns = ...
local logLimit, historyLimit = 200, 20000

-- Candidate final-step quest IDs from public Classic Era references; unverified in the Forever client.
-- Only content whose access is the quest completion flag itself is listed.
local attunementQuests = {
    { key = "molten-core", quests = { 7848, 7487 } },
    { key = "blackwing-lair", quests = { 7761 } },
    { key = "naxxramas", quests = { 9121, 9122, 9123 } },
}

local completed
local historyStale = true

local function logApis()
    return ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), ns.Api(C_QuestLog, "GetInfo", GetQuestLogTitle)
end

local function historyApi()
    return ns.Api(C_QuestLog, "GetAllCompletedQuestIDs", GetQuestsCompleted)
end

local function flagApi()
    return ns.Api(C_QuestLog, "IsQuestFlaggedCompleted", IsQuestFlaggedCompleted)
end

local function readActive()
    if not ns.capabilities.quests then return end
    local count = ns.Integer(ns.Read(logApis(), "number"), 0)
    if not count then return end
    local active = {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    for i = 1, math.min(count, logLimit) do
        local id
        if modern then
            local row = ns.Read(modern, "table", i)
            if row and ns.Value(row.isHeader, "boolean") == false then
                id = ns.Integer(row.questID, 1)
            end
        else
            local ok, _, _, _, header, _, _, _, questId = ns.Call(GetQuestLogTitle, i)
            if ok and ns.Value(header, "boolean") == false then
                id = ns.Integer(questId, 1)
            end
        end
        if id then active[#active + 1] = id end
    end
    return active
end

-- Accepts an array of quest IDs or the older map of quest ID to true. Only explicit entries are evidence.
local function readHistory()
    if not ns.capabilities.questHistory then return end
    local rows = ns.Read(historyApi(), "table")
    if not rows then return end
    local ids, seen, scanned = {}, {}, 0
    for key, value in pairs(rows) do
        scanned = scanned + 1
        if scanned > historyLimit then break end
        local id = ns.Value(value, "boolean") == true and ns.Integer(key, 1) or ns.Integer(value, 1)
        if id and not seen[id] then
            seen[id] = true
            ids[#ids + 1] = id
        end
    end
    table.sort(ids)
    return ids
end

-- A row needs positive evidence: a completion flag read as true, or a listed quest in the visible log.
local function readAttunements(active)
    local flagged = ns.capabilities.questFlags and flagApi()
    if not flagged and not active then return end
    local inLog = {}
    for _, id in ipairs(active or {}) do inLog[id] = true end
    local rows = {}
    for _, attunement in ipairs(attunementQuests) do
        local state
        for _, id in ipairs(attunement.quests) do
            if flagged and ns.Read(flagged, "boolean", id) == true then
                state = "complete"
                break
            elseif inLog[id] then
                state = "inProgress"
            end
        end
        if state then rows[#rows + 1] = { key = attunement.key, state = state } end
    end
    return rows
end

local function capture()
    local active = readActive()
    if historyStale then
        local history = readHistory()
        if history then completed, historyStale = history, false end
    end
    -- The active log is not completion history, even for quests ready to turn in; `completed` comes only from the history API.
    if active or completed then
        ns.SetSection("quests", { completeness = "partial", active = active, completed = completed })
    end
    local attunements = readAttunements(active)
    if attunements then
        ns.SetSection("attunements", { completeness = "partial", attunements = attunements }, "quests")
    end
end

ns.Capability("quests", function()
    local count, row = logApis()
    return count and row
end)
ns.Capability("questHistory", historyApi)
ns.Capability("questFlags", flagApi)
-- Completion history is reread on world entry and after a turn-in, not on every quest log update.
ns.On("PLAYER_ENTERING_WORLD", function() historyStale = true end)
ns.On("QUEST_TURNED_IN", function() historyStale = true end)
ns.Observe("quests", capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE", "QUEST_TURNED_IN")
