-- Unverified in a live Forever client
local _, ns = ...
local isOpen = false

ns.On("TRADE_SKILL_SHOW", function()
    isOpen = true
end)
ns.On("TRADE_SKILL_CLOSE", function()
    isOpen = false
end)

local function capture()
    local trade = ns.capabilities.professions and ns.Value(C_TradeSkillUI, "table")
    if not isOpen or not trade
        or ns.Read(trade.IsTradeSkillLinked, "boolean") ~= false
        or ns.Read(trade.IsTradeSkillGuild, "boolean") ~= false then
        return
    end
    local info = ns.Read(trade.GetBaseProfessionInfo, "table")
    if not info then
        return
    end
    local skillLine = ns.Integer(info.skillLineID, 1)
    local skill = ns.Integer(info.skillLevel, 0)
    if skillLine and skill then
        ns.SetSection("professions", { completeness = "partial", skills = {
            {
                professionKey = string.format("skill-line:%d", skillLine),
                skill = skill,
                maxSkill = ns.Integer(info.maxSkillLevel, 1),
            },
        } })
    end
end

ns.Observe(capture, "TRADE_SKILL_SHOW", "SKILL_LINES_CHANGED")
