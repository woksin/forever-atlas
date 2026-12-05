local _, ns = ...
local section, logLimit, objectiveLimit, rowLimit = "questItemNeeds", 200, 32, 128
local deferred = false

local function entry(index, modern)
    if modern then
        local row = ns.Read(modern, "table", index)
        if row and ns.Value(row.isHeader, "boolean") == false then
            return ns.Integer(row.questID, 1), ns.Plain(row.title, 256)
        end
        return nil, nil, row and ns.Value(row.isHeader, "boolean") == true
    end
    local ok, title, _, _, isHeader, _, _, _, questId = ns.Call(GetQuestLogTitle, index)
    if ok and ns.Value(isHeader, "boolean") == false then
        return ns.Integer(questId, 1), ns.Plain(title, 256)
    end
    return nil, nil, ok and ns.Value(isHeader, "boolean") == true
end

local function objectives(id, index, modern)
    if modern then
        local rows = ns.Read(modern, "table", id)
        if not rows then return end
        local count = ns.Integer(#rows, 0, objectiveLimit)
        if not count then return end
        local result = {}
        for i = 1, count do
            local row = ns.Value(rows[i], "table")
            if not row then return end
            -- Never parse localized objective text or use its position as an item id.
            result[i] = { text = ns.Plain(row.text, 256), have = ns.Integer(row.numFulfilled, 0, 1000000),
                need = ns.Integer(row.numRequired, 0, 1000000), finished = ns.Value(row.finished, "boolean"),
                itemId = ns.Value(row.type, "string") == "item" and ns.Integer(row.itemID, 1) or nil }
        end
        return result
    end
    local count = ns.Integer(ns.Read(GetNumQuestLeaderBoards, "number", index), 0, objectiveLimit)
    if not count then return end
    local result = {}
    for i = 1, count do
        local ok, text, _, finished = ns.Call(GetQuestLogLeaderBoard, i, index)
        if not ok then return end
        result[i] = { text = ns.Plain(text, 256), finished = ns.Value(finished, "boolean") }
    end
    return result
end

local function capture()
    if ns.Read(InCombatLockdown, "boolean") ~= false then deferred = true; return end
    deferred = false
    if not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local now = ns.Now()
    local modern = ns.Api(C_QuestLog, "GetInfo")
    local reader = ns.Api(C_QuestLog, "GetQuestObjectives")
    local count = ns.Integer(ns.Read(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "number"), 0, logLimit)
    if not now or not count or not (reader or ns.Value(GetQuestLogLeaderBoard, "function")) then return end
    local rows, seen = {}, {}
    for index = 1, count do
        local id, title, header = entry(index, modern)
        if not header then
            if not id or not title or seen[id] then return end
            seen[id] = true
            local quest = objectives(id, index, reader)
            if not quest or #rows + #quest > rowLimit then return end
            for i, row in ipairs(quest) do
                if not row.text then return end
                row.questId, row.questTitle, row.objective = id, title, i
                rows[#rows + 1] = row
            end
        end
    end
    -- Only a readable log replaces earlier evidence. An observed empty list clears old objectives.
    ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, now)
end

ns.Observe(section, capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE")
ns.ObserveEvent(section, "UNIT_QUEST_LOG_CHANGED", function(unit)
    if ns.Value(unit, "string") == "player" then ns.QueueCategory(section) end
end)
ns.ObserveEvent(section, "PLAYER_REGEN_ENABLED", function()
    if deferred then ns.QueueCategory(section) end
end)
