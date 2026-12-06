local _, ns = ...
local category, configLimit, rowLimit = "repeatableQuests", 16, 32
local maximumTime = 253402300799

local function assumptions()
    return ns.Value(ns.db.repeatableQuestAssumptions, "table") or {}
end

local function cadenceOf(frequency)
    frequency = ns.Integer(frequency, 0)
    if not frequency then return end
    local enums = ns.Value(Enum, "table")
    local questFrequency = enums and ns.Value(enums.QuestFrequency, "table")
    if frequency == (questFrequency and ns.Integer(questFrequency.Daily, 1) or ns.Integer(LE_QUEST_FREQUENCY_DAILY, 1)) then return "daily" end
    if frequency == (questFrequency and ns.Integer(questFrequency.Weekly, 1) or ns.Integer(LE_QUEST_FREQUENCY_WEEKLY, 1)) then return "weekly" end
end

local function logReadings()
    local rows = {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    local count = ns.Integer(ns.Read(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "number"), 0)
    for index = 1, math.min(count or 0, 200) do
        local id, name, cadence
        if modern then
            local row = ns.Read(modern, "table", index)
            if row and ns.Value(row.isHeader, "boolean") == false then
                id, name = ns.Integer(row.questID, 1), ns.Plain(row.title, 128)
                cadence = cadenceOf(row.frequency)
            end
        else
            local ok, title, _, _, header, _, _, frequency, questId = ns.Call(GetQuestLogTitle, index)
            if ok and ns.Value(header, "boolean") == false then
                id, name, cadence = ns.Integer(questId, 1), ns.Plain(title, 128), cadenceOf(frequency)
            end
        end
        if id then rows[id] = { name = name, cadence = cadence } end
    end
    return rows
end

local function priorReadings(section, now, turnedInId)
    local rows = {}
    if not section then return rows end
    for _, row in ipairs(ns.Value(section.rows, "table") or {}) do
        local id = ns.Value(row, "table") and ns.Integer(row.questId, 1)
        local turnedIn = id and ns.Integer(row.turnedInAt, 1, now)
        local days = id and (row.cadence == "daily" and 2 or row.cadence == "weekly" and 8)
        if days and ((turnedIn and now - turnedIn < days * 86400) or id == turnedInId) then rows[id] = row end
    end
    return rows
end

local function capture(turnedInId)
    if not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local now = ns.Now()
    if not now then return end
    local section = ns.Value(ns.character.sections[category], "table")
    if section and section.version ~= 1 then return end
    local config, log, prior = assumptions(), logReadings(), priorReadings(section, now, turnedInId)
    local ids, included, rows = {}, {}, {}
    local function add(id)
        if not included[id] then ids[#ids + 1], included[id] = id, true end
    end
    for id in pairs(config) do if ns.Integer(id, 1) then add(id) end end
    if turnedInId then add(turnedInId) end
    local recent = {}
    for id in pairs(prior) do if not included[id] then recent[#recent + 1] = id end end
    table.sort(recent, function(a, b)
        local first, second = prior[a].turnedInAt, prior[b].turnedInAt
        return first == second and a < b or first > second
    end)
    for _, id in ipairs(recent) do add(id) end
    local logIds = {}
    for id, entry in pairs(log) do if entry.cadence then logIds[#logIds + 1] = id end end
    table.sort(logIds)
    for _, id in ipairs(logIds) do add(id) end
    local flag = ns.Api(C_QuestLog, "IsQuestFlaggedCompleted", IsQuestFlaggedCompleted)
    for _, id in ipairs(ids) do
        local entry, previous, assumption = log[id], prior[id], ns.Value(config[id], "table")
        local observedCadence = (entry and entry.cadence) or (previous and not previous.cadenceAssumed and previous.cadence)
        local assumedCadence = assumption and (assumption.cadence == "daily" or assumption.cadence == "weekly") and assumption.cadence
        local cadence = observedCadence or assumedCadence
        if cadence then
            local useAssumption = assumedCadence == cadence
            rows[#rows + 1] = {
                questId = id, cadence = cadence, cadenceAssumed = not observedCadence,
                name = (entry and entry.name) or (previous and ns.Plain(previous.name, 128)),
                assumeResetFlag = useAssumption and assumption.flag == true,
                seenInLog = entry ~= nil, completionFlag = ns.Read(flag, "boolean", id),
                turnedInAt = id == turnedInId and now or (previous and ns.Integer(previous.turnedInAt, 1, now)),
                rewardCopper = useAssumption and ns.Integer(assumption.rewardCopper, 0, 100000000) or nil,
                reputation = useAssumption and ns.Integer(assumption.reputation, 0, 100000) or nil,
            }
            if #rows == rowLimit then break end
        end
    end
    table.sort(rows, function(a, b) return a.questId < b.questId end)
    if #rows > 0 or section then
        local duration = ns.Integer(ns.Read(ns.Api(C_DateAndTime, "GetSecondsUntilDailyReset", GetQuestResetTime), "number"), 1, 172800)
        ns.SetSection(category, { version = 1, completeness = "partial", rows = rows,
            dailyResetAt = duration and ns.Integer(now + duration, now + 1, maximumTime) }, nil, now)
    end
end

ns.Observe(category, capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE")
ns.ObserveEvent(category, "QUEST_TURNED_IN", function(id)
    id = ns.Integer(id, 1)
    if id and ns.Enabled(category) then capture(id) end
end)

function ns.RepeatableQuests(argument)
    local text = ns.L.repeatableQuests
    if #argument > 160 then ns.Report(text.help); return end
    local config = assumptions()
    local remove = argument:match("^remove%s+(%d+)%s*$")
    local id, cadence, copper, reputation, flag = argument:match("^(%d+)%s+(%a+)%s+([%d%-]+)%s+([%d%-]+)%s+(%a+)%s*$")
    id = ns.Integer(tonumber(remove or id), 1)
    if not id then ns.Report(text.help); return end
    if remove then
        config[id] = nil
    else
        local money, rep = ns.Integer(tonumber(copper), 0, 100000000), ns.Integer(tonumber(reputation), 0, 100000)
        if (cadence ~= "daily" and cadence ~= "weekly") or (flag ~= "flag" and flag ~= "noflag")
            or (copper ~= "-" and not money) or (reputation ~= "-" and not rep) then ns.Report(text.help); return end
        local count = 0
        for _ in pairs(config) do count = count + 1 end
        if not config[id] and count >= configLimit then ns.Report(text.limit); return end
        config[id] = { cadence = cadence, rewardCopper = money, reputation = rep, flag = flag == "flag" }
    end
    ns.db.repeatableQuestAssumptions = config
    ns.Touch()
    ns.QueueCategory(category)
    ns.Report(text.saved)
end
