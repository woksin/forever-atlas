local _, ns = ...

local function capture()
    if not ns.capabilities.quests then return end
    local count = ns.Integer(ns.Read(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "number"), 0)
    if not count then return end
    local quests = {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    for i = 1, math.min(count, 200) do
        local id, complete
        if modern then
            local row = ns.Read(modern, "table", i)
            if row and ns.Value(row.isHeader, "boolean") == false then
                id = ns.Integer(row.questID, 1)
                complete = id and ns.Read(ns.Api(C_QuestLog, "IsComplete"), "boolean", id)
            end
        else
            local ok, _, _, _, header, _, status, _, questId = ns.Call(GetQuestLogTitle, i)
            if ok and ns.Value(header, "boolean") == false then
                id = ns.Integer(questId, 1)
                local known = ns.Integer(status, -1, 1)
                if known ~= nil then complete = known == 1 end
            end
        end
        if id then quests[#quests + 1] = { questId = id, complete = complete } end
    end
    ns.SetSection("quests", { completeness = "partial", quests = quests })
end

ns.Capability("quests", function()
    return ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries) and ns.Api(C_QuestLog, "GetInfo", GetQuestLogTitle)
end)
ns.Observe("quests", capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE")
