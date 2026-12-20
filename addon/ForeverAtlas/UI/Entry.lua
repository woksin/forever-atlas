local _, ns = ...

local staleDays = 7 -- Settings → Data coverage uses the same strict seven-day cutoff.
local staleSeconds = staleDays * 86400
-- Per-character snapshots (including mailbox scans), not logs written only when an event occurs.
local staleSections = {
    { id = "bags", capability = "containers" },
    { id = "bank", capability = "containers", action = "bank" },
    { id = "mail", action = "mail" },
    { id = "auctionMail", category = "mail", capability = "auctionInvoices", action = "mail" },
    { id = "equipment" },
    { id = "repairQuote", action = "repairQuote" },
    { id = "money" },
    { id = "currencies" },
    { id = "professions", action = "professions" },
    { id = "recipes", category = "professions", requires = "professions", action = "professions" },
    { id = "stats" },
    { id = "talents" },
    { id = "specSnapshot" },
    { id = "quests", timestamp = "activeObservedAt" },
    { id = "questHistory", section = "quests", timestamp = "completedObservedAt" },
    { id = "reputation" },
    { id = "lockouts", action = "lockouts" },
    { id = "auctions", action = "auctions" },
    { id = "worldBuffs" },
    { id = "playedTime" },
    { id = "pvpProgress" },
    { id = "mounts" },
    { id = "companions" },
    { id = "titles" },
    { id = "toys" },
    { id = "clientBuild" },
    { id = "addonCost", action = "addonCost" },
    { id = "legacyPoints", section = "foreverProgression", reading = "legacyPoints", capability = "foreverLegacyPoints" },
    { id = "wellRested", section = "foreverProgression", reading = "wellRested", capability = "foreverWellRested" },
    { id = "legacyChallenges", section = "foreverProgression", reading = "challenges", capability = "foreverLegacyChallenges" },
    { id = "libraryBooks", section = "foreverProgression", reading = "libraryBooks", capability = "foreverLibraryBooks", action = "libraryBooks" },
}

local function snapshotTime(sections, row, now)
    local section = ns.Value(sections[row.section or row.id], "table")
    if not section or ns.Value(section.completeness, "string") == "unknown" then return end
    if row.reading then section = ns.Value(section[row.reading], "table") end
    return section and ns.Integer(section[row.timestamp or "observedAt"], 1, now)
end

local function canObserve(row)
    local flags = ns.capabilities
    return ns.Enabled(row.category or row.section or row.id) and flags[row.capability or row.id]
        and (not row.requires or flags[row.requires])
end

local function reportStale()
    ns.ReportScanCounts()
    local text = ns.L.stale
    if not ns.Enabled("identity") then ns.Report(text.disabled); return end
    local key = ns.LiveCharacterKey()
    local character = key and ns.Value(ns.db.characters[key], "table")
    local sections = character and ns.Value(character.sections, "table")
    if not sections then ns.Report(text.noCharacter); return end
    local now = ns.Now()
    if not now then ns.Report(text.noClock); return end

    local reported = false
    for _, row in ipairs(staleSections) do
        if canObserve(row) then
            local observedAt = snapshotTime(sections, row, now)
            if not observedAt or now - observedAt > staleSeconds then
                if not reported then ns.Report(string.format(text.title, staleDays)) end
                -- The capture time is already local; the version that wrote a section is not stored per section, so it is not shown here.
                local state = observedAt and string.format(text.staleAge, ns.RelativeAge(now - observedAt)) or text.unknown
                ns.Report(string.format(text.row, text.sections[row.id], state,
                    text.actions[row.action or "login"]))
                reported = true
            end
        end
    end
    if not reported then ns.Report(string.format(text.noGaps, staleDays)) end
end

local function characterName(key)
    key = ns.Plain(key, 128)
    local character = key and ns.Value(ns.db.characters[key], "table")
    return character and ns.Plain(character.name, 128)
end

local function dueCharacter(name)
    if name == "" then return ns.LiveCharacterKey() end
    local wanted = ns.Plain(name, 128)
    if not wanted then return end
    wanted = wanted:lower()
    local match
    for key in pairs(ns.db.characters) do
        local candidate = characterName(key)
        if candidate and candidate:lower() == wanted then
            if match then return nil, true end
            match = key
        end
    end
    return match
end

local function reportDue(name)
    local text = ns.L.due
    if not ns.Enabled("identity") then ns.Report(ns.L.stale.disabled); return end
    local key, ambiguous = dueCharacter(name)
    local label = characterName(key)
    if not label then
        ns.Report(ambiguous and text.ambiguous or name == "" and ns.L.stale.noCharacter or text.unknownCharacter)
        return
    end
    local cache, now = ns.AgendaForDue(key)
    if not cache then ns.Report(text.unavailable); return end

    local header = string.format(text.title, label, ns.RelativeAge(now - cache.generatedAt))
    if now >= cache.expiresAt then header = header .. text.stale end
    ns.Report(header)
    local count, kinds = 0, text.kinds or ns.L.agendaKinds
    -- The Connector writes the earliest rows first. Past dates do not prove events occurred.
    for _, item in ipairs(cache.items) do
        if item.at > now then
            local row = string.format(text.row, ns.AgendaTime(item.at), kinds[item.kind], item.label)
            ns.Report(item.status == "stale" and row .. text.staleSnapshot or row)
            count = count + 1
            if count == 3 then break end
        end
    end
    if count == 0 then ns.Report(text.empty) end
end

local prefix = "/fatlas"
local help = ns.L.slashCommands
local registry = {
    { name = "", description = help.open, needsCache = false, run = function() ns.Open("today") end },
    { name = "help", description = help.help, needsCache = false, run = function() ns.ShowSlashHelp(ns.Report, ns.Report) end },
    { name = "status", description = help.status, needsCache = false, run = ns.Status },
    { name = "stale", description = help.stale, needsCache = false, run = reportStale },
    { name = "cost", description = help.cost, needsCache = false, run = ns.ReportAddonCost },
    { name = "due", description = help.due, argument = help.character, needsCache = true, run = reportDue },
    { name = "panel", description = help.panel, needsCache = true, run = function() ns.ToggleCompactPanel() end },
    { name = "plan", description = help.plan, needsCache = true, run = function() ns.TogglePlanHud() end },
    { name = "session", description = help.session, needsCache = false, run = function() ns.Open("session") end },
    { name = "watch", description = help.watch, needsCache = false, run = ns.WatchQuests },
    { name = "repeatable", description = help.repeatable, needsCache = false, run = ns.RepeatableQuests },
    { name = "note", description = help.note, argument = help.noteArgument, needsCache = false, run = ns.QuickNote },
    { name = "export", description = help.export, needsCache = false, run = ns.Export },
}

local function invocation(name)
    return name == "" and prefix or prefix .. " " .. name
end

function ns.ShowSlashHelp(title, row)
    title(help.title)
    for _, entry in ipairs(registry) do
        local usage = invocation(entry.name)
        if entry.argument then usage = usage .. " " .. entry.argument end
        row(string.format(help.row, usage, entry.description, entry.needsCache and help.cacheRequired or help.cacheOptional))
    end
end

local function editDistance(word, name)
    local previous, current = {}, {}
    for j = 0, #name do previous[j] = j end
    for i = 1, #word do
        current[0] = i
        local byte = word:byte(i)
        for j = 1, #name do
            local substitution = byte == name:byte(j) and 0 or 1
            current[j] = math.min(previous[j] + 1, current[j - 1] + 1, previous[j - 1] + substitution)
        end
        previous, current = current, previous
    end
    return previous[#name]
end

local function reportUnknown(word)
    -- Only suggest within two edits; the length check also bounds the distance calculation.
    local nearest, best = nil, 3
    for _, entry in ipairs(registry) do
        local name = entry.name
        if name ~= "" and math.abs(#word - #name) < best then
            local distance = editDistance(word, name)
            if distance < best then nearest, best = name, distance end
        end
    end
    if nearest then
        ns.Report(string.format(help.suggest, invocation(nearest), invocation("help")))
    else
        ns.Report(string.format(help.unknown, invocation("help")))
    end
end

local function command(message)
    if not ns.db then ns.Report(ns.L.chat.savedVariables); return end
    local word, argument = (ns.Value(message, "string") or ""):match("^%s*(%S*)%s*(.-)%s*$")
    word = word:lower()
    for _, entry in ipairs(registry) do
        if word == entry.name then return entry.run(argument) end
    end
    reportUnknown(word)
end

local function register()
    local commands = ns.Value(SlashCmdList, "table")
    if not commands then return end
    if commands.FOREVERATLAS or SLASH_FOREVERATLAS1 or SLASH_FOREVERATLAS2 then
        ns.Report(ns.L.chat.slashRegistered)
        return
    end
    local atlasAvailable = true
    for name, alias in pairs(_G) do
        if type(name) == "string" and name:match("^SLASH_") and ns.Value(alias, "string") then
            local lower = alias:lower()
            if lower == prefix then
                ns.Report(ns.L.chat.slashTaken)
                return
            end
            if lower == "/atlas" then atlasAvailable = false end
        end
    end
    SLASH_FOREVERATLAS1 = prefix
    if atlasAvailable then SLASH_FOREVERATLAS2 = "/atlas" end
    commands.FOREVERATLAS = command
end

ns.On("PLAYER_LOGIN", register)

local function reportRaidPrepAtLogin()
    if ns.Setting("raidPrepLoginNotice") ~= true then return end
    local prep, now = ns.CachedRaidPrep()
    if not prep then return end
    local count = 0
    for _, assignment in ipairs(prep.items) do
        local raid = assignment.raid
        if raid and not raid.cancelled and raid.plannedAt > now and raid.plannedAt <= now + 86400 then count = count + 1 end
    end
    if count > 0 then ns.Report(string.format(ns.L.raidPrepLoginMessage, count)) end
end

local enteredWorld = false
ns.On("PLAYER_ENTERING_WORLD", function()
    if enteredWorld then return end
    enteredWorld = true
    if ns.Setting("raidPrepLoginNotice") ~= true then return end
    -- Identity capture is normally queued on the same event; wait for it before matching the cache.
    if not ns.Call(ns.Api(C_Timer, "After"), 1, reportRaidPrepAtLogin) then reportRaidPrepAtLogin() end
end)
