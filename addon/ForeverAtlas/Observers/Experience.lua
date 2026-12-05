local _, ns = ...
local category = "xpGains"
local maximumSpans, maximumGains = 8, 80
local spanSeconds = 300
local baseline, span, database
local messages, messageCount = {}, 0

-- Match only the client's own localized templates. No message text or source names are saved.
local function compile(template)
    template = ns.Plain(template, 512)
    if not template then return end
    local parts, slots, index = { "^" }, {}, 1
    while index <= #template do
        local char = template:sub(index, index)
        if char == "%" then
            local position, kind = template:sub(index):match("^%%(%d+)%$([ds])")
            if position then
                index = index + #position + 1
            else
                kind = template:sub(index + 1, index + 1)
            end
            if kind == "d" or kind == "s" then
                slots[#slots + 1] = tonumber(position) or #slots + 1
                parts[#parts + 1] = kind == "d" and "(%d+)" or "(.-)"
                index = index + 2
            elseif kind == "%" then
                parts[#parts + 1], index = "%%", index + 2
            else
                return -- Do not interpret an unrecognized template directive.
            end
        else
            parts[#parts + 1], index = char:gsub("([%(%)%.%%%+%-%*%?%[%]%^%$])", "%%%1"), index + 1
        end
    end
    if #slots > 0 and #slots <= 6 then return table.concat(parts) .. "$", slots end
end

local function template(value, cause, total, bonus)
    local pattern, slots = compile(value)
    if pattern then return { pattern = pattern, slots = slots, cause = cause, total = total, bonus = bonus } end
end

local function chatTemplates()
    return {
        kill = {
            template(COMBATLOG_XPGAIN_EXHAUSTION1_GROUP, "kill", 2, 3),
            template(COMBATLOG_XPGAIN_EXHAUSTION1_RAID, "kill", 2, 3),
            template(COMBATLOG_XPGAIN_EXHAUSTION1, "kill", 2, 3),
            template(COMBATLOG_XPGAIN_FIRSTPERSON_GROUP, "kill", 2),
            template(COMBATLOG_XPGAIN_FIRSTPERSON_RAID, "kill", 2),
            template(COMBATLOG_XPGAIN_FIRSTPERSON, "kill", 2),
        },
        system = { template(ERR_ZONE_EXPLORED_XP, "exploration", 2), template(ERR_ZONE_EXPLORED_XP_FORMAT, "exploration", 2) },
    }
end

local function bar(now)
    local level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1, 1000)
    local xp = ns.Integer(ns.Read(UnitXP, "number", "player"), 0)
    local max = ns.Integer(ns.Read(UnitXPMax, "number", "player"), 0)
    if level and xp and max and xp <= max then return { at = now, level = level, xp = xp, max = max } end
end

local function delta(before, after)
    if before.level == after.level and before.max == after.max then return after.xp - before.xp end
    -- The level and the bar can update separately. Do not count a rollover unless both changed.
    if after.level == before.level + 1 and after.max ~= before.max and before.max > 0 then
        return before.max - before.xp + after.xp
    end
end

function ns.ResetExperienceObservation()
    baseline, span, database = nil, nil, ns.db
    messages, messageCount = {}, 0
end

local function previousSpans(now)
    local section = ns.character.sections[category]
    if not section then return {} end
    if type(section) ~= "table" or section.version ~= 1 or type(section.spans) ~= "table" then return end
    if ns.Integer(section.observedAt, 1, 253402300799) and section.observedAt > now then return end
    return section.spans
end

local function persist(previous, replacement, now)
    local retained = {}
    for _, row in ipairs(previous) do
        if row.recordId ~= replacement.recordId then retained[#retained + 1] = row end
    end
    if #retained >= maximumSpans then table.remove(retained, 1) end
    retained[#retained + 1] = replacement
    ns.SetSection(category, { version = 1, completeness = "partial", spans = retained }, nil, now)
    return ns.character.sections[category] and ns.character.sections[category].spans == retained
end

local function gainsFor(at, gained, reported, count)
    if gained <= 0 then return {} end
    local total = 0
    for _, entry in ipairs(reported) do total = total + entry.xp end
    if total == gained and count == #reported then return reported end
    -- A changed bar proves XP, but not which source(s) contributed an unresolved change.
    return { { at = at, xp = gained, cause = "other" } }
end

local function append(previous, gains, now, complete)
    local stored = previous[#previous]
    local rows = {}
    if stored and stored.recordId == span.id then
        for _, gain in ipairs(stored.gains) do rows[#rows + 1] = gain end
    elseif span.saved then
        -- A local storage cleanup removed the in-progress data. Do not recreate it.
        span = { id = ns.RandomToken("xp", now), startedAt = now }
    end
    if #rows + #gains > maximumGains then
        span = { id = ns.RandomToken("xp", now), startedAt = now }
        rows = {}
    end
    for _, gain in ipairs(gains) do
        gain.at = math.min(now, math.max(span.startedAt, gain.at))
        rows[#rows + 1] = gain
    end
    local duration = now - span.startedAt
    local endedAt = complete and duration >= spanSeconds and now or nil
    if #rows > 0 and (#gains > 0 or endedAt) then
        span.saved = persist(previous, { recordId = span.id, startedAt = span.startedAt, endedAt = endedAt, gains = rows }, now)
        if not span.saved then span = nil end
    end
    if endedAt then span = nil end
end

local function observe(logout)
    if database ~= ns.db or not ns.Enabled(category) or not ns.character or (span and span.key ~= ns.characterKey) then
        ns.ResetExperienceObservation()
    end
    local reported, count = messages, messageCount
    messages, messageCount = {}, 0
    if not ns.Enabled(category) or not ns.character then return end
    local now = ns.Now()
    local previous = now and previousSpans(now)
    local after = previous and bar(now)
    local before = baseline
    local gained = before and after and before.at <= now and delta(before, after)
    if not after or (before and not ns.Integer(gained, 0)) then
        baseline, span = nil, nil
        return
    end
    baseline = after
    if not before then return end
    span = span or { id = ns.RandomToken("xp", before.at), startedAt = before.at }
    if now - span.startedAt > 86400 then span = nil; return end
    -- An explicit report the bar could not account for makes this span ineligible for pace.
    if gained == 0 and count > 0 then span = nil; return end
    append(previous, gainsFor(now, gained, reported, count), now, logout or now - span.startedAt >= spanSeconds)
    if span then span.key = ns.characterKey end
end

local function note(cause, xp, rested)
    if not ns.Enabled(category) then return end
    local at = ns.Now()
    if not (xp and at) then return end
    messageCount = math.min(maximumGains + 1, messageCount + 1)
    if #messages < maximumGains then messages[#messages + 1] = { at = at, xp = xp, cause = cause, restedXp = rested } end
    ns.QueueCategory(category)
end

local templates
local function chat(channel, message)
    message = ns.Value(message, "string")
    if not message or #message > 1024 then return end
    templates = templates or chatTemplates()
    -- Optional globals can leave holes. Exhaustion variants are tried before plain kill variants.
    for index = 1, channel == "kill" and 6 or 2 do
        local rule = templates[channel][index]
        if rule then
            local captures = { message:match(rule.pattern) }
            if captures[1] then
                local args = {}
                for i, slot in ipairs(rule.slots) do args[slot] = captures[i] end
                local xp = ns.Integer(tonumber(args[rule.total]), 1)
                local bonus = xp and rule.bonus and ns.Integer(tonumber(args[rule.bonus]), 1, xp) or nil
                note(rule.cause, xp, bonus)
                return
            end
        end
    end
end

ns.Capability(category, function()
    return type(UnitXP) == "function" and type(UnitXPMax) == "function" and type(UnitLevel) == "function"
end)
ns.Observe(category, function() observe(false) end, "PLAYER_LOGIN", "PLAYER_LEVEL_UP")
ns.ObserveEvent("xpGains", "PLAYER_XP_UPDATE", function(unit)
    if ns.Value(unit, "string") == "player" then ns.QueueCategory(category) end
end)
ns.ObserveEvent("xpGains", "QUEST_TURNED_IN", function(_, rewardXp) note("quest", ns.Integer(rewardXp, 1)) end)
ns.ObserveEvent("xpGains", "CHAT_MSG_COMBAT_XP_GAIN", function(message) chat("kill", message) end)
ns.ObserveEvent("xpGains", "CHAT_MSG_SYSTEM", function(message) chat("system", message) end)
ns.ObserveEvent("xpGains", "PLAYER_LOGOUT", function() observe(true) end)
