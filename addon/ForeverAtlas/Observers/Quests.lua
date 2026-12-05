local _, ns = ...
local logLimit, historyLimit = 200, 20000
local historyStale = true
local historyRefresh = 0

function ns.InvalidateQuestHistory() historyStale = true end

local function logApis()
    return ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), ns.Api(C_QuestLog, "GetInfo", GetQuestLogTitle)
end

local function historyApi()
    return ns.Api(C_QuestLog, "GetAllCompletedQuestIDs", GetQuestsCompleted)
end

local function readActive()
    if not ns.capabilities.quests then return end
    local count = ns.Integer(ns.Read(logApis(), "number"), 0)
    if not count then return end
    local active, names, seen = {}, {}, {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    for i = 1, math.min(count, logLimit) do
        local id, title
        if modern then
            local row = ns.Read(modern, "table", i)
            if row and ns.Value(row.isHeader, "boolean") == false then
                id, title = ns.Integer(row.questID, 1), ns.Plain(row.title, 256)
            end
        else
            local ok, name, _, _, header, _, _, _, questId = ns.Call(GetQuestLogTitle, i)
            if ok and ns.Value(header, "boolean") == false then
                id, title = ns.Integer(questId, 1), ns.Plain(name, 256)
            end
        end
        if id and not seen[id] then
            seen[id] = true
            active[#active + 1] = id
            if title then names[#names + 1] = { questId = id, name = title } end
        end
    end
    return active, names
end

-- Only the client completion API supplies history. A ready-to-turn-in log row is not a completion.
local function readHistory()
    if not ns.capabilities.questHistory then return end
    local rows = ns.Read(historyApi(), "table")
    ns.NoteApiReply("questHistory", rows ~= nil and next(rows) ~= nil)
    if not rows then return end
    local ids, seen, scanned = {}, {}, 0
    local modern = ns.Api(C_QuestLog, "GetAllCompletedQuestIDs")
    for key, value in pairs(rows) do
        scanned = scanned + 1
        if scanned > historyLimit then break end
        local id
        if modern then
            id = ns.Integer(value, 1)
        elseif ns.Value(value, "boolean") == true then
            id = ns.Integer(key, 1)
        end
        if id and not seen[id] then
            seen[id] = true
            ids[#ids + 1] = id
        end
    end
    table.sort(ids)
    return ids
end

local function capture()
    local now = ns.Now()
    if not now or not ns.character then return end
    local active, names = readActive()
    local completed = historyStale and readHistory() or nil
    if not active and not completed then return end
    local old = ns.character.sections.quests or {}
    ns.SetSection("quests", {
        completeness = "partial",
        active = active or old.active,
        activeNames = names or old.activeNames,
        activeObservedAt = active and now or old.activeObservedAt,
        completed = completed or old.completed,
        completedObservedAt = completed and now or old.completedObservedAt,
    })
    -- The section can be rejected at the export byte limit; leave history stale in that case.
    if completed and ns.character.sections.quests and ns.character.sections.quests.completed == completed then historyStale = false end
end

ns.Capability("quests", function()
    local count, row = logApis()
    return count and row
end)
ns.Capability("questHistory", historyApi)
ns.ObserveEvent("quests", "PLAYER_ENTERING_WORLD", function() historyStale = true end)
ns.ObserveEvent("quests", "QUEST_TURNED_IN", function()
    -- The completion flag can arrive after QUEST_TURNED_IN. Coalesce turn-ins and refresh after the client catches up.
    historyRefresh = historyRefresh + 1
    local refresh = historyRefresh
    local function queueRefresh()
        if refresh ~= historyRefresh then return end
        historyStale = true
        ns.QueueCategory("quests")
    end
    if not ns.Call(ns.Api(C_Timer, "After"), 1, function() ns.RunObserver("quests", queueRefresh) end) then
        historyStale = true
        ns.QueueCategory("quests")
    end
end)
ns.Observe("quests", capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE")
