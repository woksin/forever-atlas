local _, ns = ...
local category = "professionSkillLines"
local maximumLines = 64

function ns.IsProfessionSkillHeader(header)
    return header == ns.Value(TRADE_SKILLS, "string") or header == ns.Value(PROFESSIONS, "string")
        or header == ns.Value(SECONDARY_SKILLS, "string") or header == ns.Value(SECONDARY_PROFESSIONS, "string")
        or header == "Professions" or header == "Trade Skills" or header == "Secondary Skills"
end

local function set(value)
    return ns.Value(value, "boolean") == true or ns.Integer(value, 1, 1) == 1
end

local function readLines(count)
    local lines, seen = {}, {}
    local included, header, found, partial
    for index = 1, count do
        local ok, name, isHeader, expanded, rank, _, _, maximum = ns.Call(GetSkillLineInfo, index)
        name = ok and ns.Plain(name, 96)
        -- Do not carry group membership past an unreadable row that might be a header.
        if not name or ns.IsSecret(isHeader) then return end
        if set(isHeader) then
            header, included = name, ns.IsProfessionSkillHeader(name)
            found = found or included
            partial = partial or (included and not set(expanded))
        elseif included and not seen[name] then
            rank, maximum = ns.Integer(rank, 0), ns.Integer(maximum, 0)
            if not rank or not maximum or #lines >= maximumLines then return end
            lines[#lines + 1] = { name = name, header = header, skill = rank, maxSkill = maximum }
            seen[name] = true
        end
    end
    if found then return lines, partial and "partial" or "complete" end
end

local function capture()
    if not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local count = ns.Integer(ns.Read(GetNumSkillLines, "number"), 1, 512)
    if not count then return end
    local lines, completeness = readLines(count)
    if not lines then return end
    ns.SetSection(category, { version = 1, completeness = completeness, lines = lines }, "professions")
end

ns.Capability(category, function()
    return ns.Value(GetNumSkillLines, "function") and ns.Value(GetSkillLineInfo, "function")
end)
ns.ObserveAs(category, "professions", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "SKILL_LINES_CHANGED", "CHAT_MSG_SKILL")
