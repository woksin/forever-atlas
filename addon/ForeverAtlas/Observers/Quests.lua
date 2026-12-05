local _, ns = ...

local function capture()
    if not ns.capabilities.quests then return end
    local count = ns.Integer(ns.Read(ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries), "number"), 0)
    if not count then return end
    local active = {}
    local modern = ns.Api(C_QuestLog, "GetInfo")
    for i = 1, math.min(count, 200) do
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
    -- The active log does not observe completed quest history, even for quests ready to turn in.
    ns.SetSection("quests", { completeness = "partial", active = active })
end

ns.Capability("quests", function()
    return ns.Api(C_QuestLog, "GetNumQuestLogEntries", GetNumQuestLogEntries) and ns.Api(C_QuestLog, "GetInfo", GetQuestLogTitle)
end)
ns.Observe("quests", capture, "PLAYER_ENTERING_WORLD", "QUEST_LOG_UPDATE")
