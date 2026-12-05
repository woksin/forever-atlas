local _, ns = ...
local category, watchLimit = "watchedQuests", 64

local function watches()
    local list = ns.Value(ns.db.watchedQuestList, "table")
    if list and list.version == 1 and ns.Integer(list.configuredAt, 1, 253402300799)
        and ns.Integer(list.revision, 1) and ns.Value(list.rows, "table") then return list end
end

local function watchedLog(wanted)
    local active = {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    local count = ns.Integer(ns.Read(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "number"), 0)
    for index = 1, math.min(count or 0, 200) do
        local id, name
        if modern then
            local row = ns.Read(modern, "table", index)
            if row and ns.Value(row.isHeader, "boolean") == false then
                id, name = ns.Integer(row.questID, 1), ns.Plain(row.title, 128)
            end
        else
            local ok, title, _, _, header, _, _, _, questId = ns.Call(GetQuestLogTitle, index)
            if ok and ns.Value(header, "boolean") == false then
                id, name = ns.Integer(questId, 1), ns.Plain(title, 128)
            end
        end
        if id and wanted[id] then active[id] = { name = name } end
    end
    return active
end

local function capture()
    local list = watches()
    if not list or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local wanted, rows, now = {}, {}, ns.Now()
    if not now then return end
    for _, watch in ipairs(list.rows) do wanted[watch.questId] = true end
    if not next(wanted) then return end
    local log = watchedLog(wanted)
    local inLog = ns.Api(C_QuestLog, "IsOnQuest", IsQuestInLog)
    local ready = ns.Api(C_QuestLog, "ReadyForTurnIn")
    local turnedIn = ns.Api(C_QuestLog, "IsQuestFlaggedCompleted", IsQuestFlaggedCompleted)
    for _, watch in ipairs(list.rows) do
        local id = watch.questId
        local entry = log[id]
        rows[#rows + 1] = {
            questId = id, at = now, name = entry and entry.name,
            inLog = entry ~= nil or ns.Read(inLog, "boolean", id),
            ready = ns.Read(ready, "boolean", id), turnedIn = ns.Read(turnedIn, "boolean", id),
        }
    end
    ns.SetSection(category, { version = 1, completeness = "partial", rows = rows }, nil, now)
end

ns.Observe(category, capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE", "QUEST_TURNED_IN")

local function trim(value) return value:match("^%s*(.-)%s*$") end

local function idsOf(input)
    local ids = {}
    for part in input:gmatch("[^,%s]+") do
        local id = part:match("^%d+$") and ns.Integer(tonumber(part), 1)
        if not id then return end
        ids[id] = true
    end
    return next(ids) and ids or nil
end

local function change(list, input, label, group, remove)
    local ids, now = idsOf(input), ns.Now()
    if not ids or not now then return end
    local byId, rows = {}, {}
    for _, row in ipairs(list.rows) do byId[row.questId] = row end
    for id in pairs(ids) do
        byId[id] = not remove and { questId = id, label = label, group = group } or nil
    end
    for _, row in pairs(byId) do rows[#rows + 1] = row end
    if #rows > watchLimit then ns.Report(ns.L.watch.limit); return true end
    local revision = ns.Integer(list.revision + 1, 1)
    if not revision then return end
    table.sort(rows, function(a, b) return a.questId < b.questId end)
    ns.db.watchedQuestList = { version = 1, configuredAt = math.max(now, list.configuredAt), revision = revision, rows = rows }
    ns.Touch()
    ns.QueueCategory(category)
    ns.Report(ns.L.watch.saved)
    return true
end

function ns.WatchQuests(argument)
    local text = ns.L.watch
    if #argument > 2048 then ns.Report(text.help); return end
    local list = watches() or { configuredAt = 0, revision = 0, rows = {} }
    if argument == "list" then
        if #list.rows == 0 then ns.Report(text.empty) end
        for _, row in ipairs(list.rows) do
            ns.Report(string.format("#%d: %s%s", row.questId, row.label, row.group and " · " .. row.group or ""))
        end
        return
    end
    -- Treat a pasted quest link as a single id, not as names, coordinates or extra numbers.
    argument = argument:gsub("|c%x%x%x%x%x%x%x%x|Hquest:(%d+)[^|]*|h.-|h|r", " %1 ")
        :gsub("|Hquest:(%d+)[^|]*|h.-|h", " %1 ")
    local remove = argument:match("^remove%s+(.+)$")
    if remove then
        if change(list, remove, nil, nil, true) then return end
    else
        local input, label, group = argument:match("^([^;]+);([^;]+);([^;]*)$")
        if not input then input, label = argument:match("^([^;]+);([^;]+)$") end
        label = label and ns.Plain(trim(label), 96)
        group = group and trim(group)
        if group == "" then group = nil end
        if input and label and (not group or ns.Plain(group, 64)) and change(list, input, label, group, false) then return end
    end
    ns.Report(text.help)
end
