local _, ns = ...
local category = "weaponSkillLines"
local maximumLines = 96

-- The Classic-style API and heading conventions are unverified on Forever. Never expand a heading.
local function readLines(count)
    local lines, seen = {}, {}
    local header, included
    for index = 1, count do
        local ok, name, isHeader, _, rank, _, _, maximum = ns.Call(GetSkillLineInfo, index)
        name = ok and ns.Plain(name, 96)
        if not name or ns.IsSecret(isHeader) then return end
        if isHeader == true or isHeader == 1 then
            header, included = name, not ns.IsProfessionSkillHeader(name)
            seen[header] = seen[header] or {}
        elseif isHeader == nil or isHeader == false or isHeader == 0 then
            if included and not seen[header][name] then
                rank = ns.Integer(rank, 0, 2147483647)
                if rank then
                    lines[#lines + 1] = { name = name, header = header, rank = rank, maxRank = ns.Integer(maximum, 0, 2147483647) }
                    seen[header][name] = true
                    if #lines >= maximumLines then break end
                end
            end
        else
            return
        end
    end
    if #lines > 0 then return lines end
end

local function capture()
    if not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local count = ns.Integer(ns.Read(GetNumSkillLines, "number"), 1, 512)
    if not count then return end
    local lines = readLines(count)
    if lines then ns.SetSection(category, { version = 1, completeness = "partial", lines = lines }, "professions") end
end

ns.Capability(category, function()
    return ns.Value(GetNumSkillLines, "function") and ns.Value(GetSkillLineInfo, "function")
end)
ns.ObserveAs(category, "professions", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "SKILL_LINES_CHANGED", "CHAT_MSG_SKILL")
