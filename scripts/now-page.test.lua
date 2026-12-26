local root = assert(arg[1], "Expected the addon directory")
local now = 1700000000
local character = "12345678-0000-4000-8000-000000000001"

local function load(caches, options)
    options = options or {}
    local ns = {}
    _G.time = function() return now end
    _G.date = os.date
    for _, name in ipairs({ "Recommendations", "Agenda", "Goals", "Route" }) do _G["ForeverAtlas" .. name] = caches[name] end
    local function loadSource(path)
        assert(loadfile(root .. "/" .. path))("ForeverAtlas", ns)
    end
    loadSource("Core.lua")
    loadSource("Locales/enUS.lua")
    ns.Enabled = function() return true end
    ns.LiveCharacterKey = function() return options.character or "local-character" end
    ns.LiveGameBuild = function() return "12345" end
    ForeverAtlasDB = { accountToken = "fixture-account", characters = {} }
    ns.db, ns.character = ForeverAtlasDB, options.observed
    loadSource("UI/Data.lua")
    loadSource("Recommendations.lua")
    loadSource("UI/Pages.lua")
    return ns
end

local function export(market, age, lifetime, extra)
    local data = { schema = 1, generatedAt = now - age, expiresAt = now - age + lifetime,
        scope = { workspaceId = "12345678-0000-4000-8000-123456789012", accountAlias = "fixture-account",
            characterKey = "local-character", build = "12345", market = market } }
    for key, value in pairs(extra) do data[key] = value end
    return data
end

local function goal(name, state, hint)
    return { name = name, measure = "Manual", state = state, isLowerBound = false, hasMissingObservations = false,
        owners = {}, hints = { hint } }
end

-- Fresh tables every time: the addon takes ownership of what it loads.
local function caches(age)
    return {
        Recommendations = export("recommendations", age, 3600, { items = {} }),
        Agenda = export("agenda", age, 3600, { items = {
            { kind = "reminder", label = "Later thing", at = now + 7200, status = "upcoming", source = "app" },
            { kind = "lockout-reset", label = "Soonest thing", at = now + 600, status = "locked", source = "app" },
            { kind = "mail-expiry", label = "Inbox", at = now + 9000, status = "upcoming", source = "app" },
        } }),
        Goals = export("goals", age, 3600, { characterId = character, goals = {
            goal("Done goal", "Reached", "Done hint"), goal("Open goal", "Open", "Next hint"),
        } }),
        Route = { schema = 1, scope = { workspaceId = "12345678-0000-4000-8000-123456789012" },
            generatedAt = now - age, expiresAt = now - age + 3600,
            waypoints = { { mapId = 1, x = 0.5, y = 0.5, label = "First stop" } } },
    }
end

local function text(ns)
    local lines = ns.NowLines()
    assert(#lines <= 5, "Now has at most five lines")
    local result = {}
    for i, line in ipairs(lines) do result[i] = line.text end
    return table.concat(result, "\n")
end

local function expect(scenario, shown, wanted, unwanted)
    for _, part in ipairs(wanted) do
        assert(shown:find(part, 1, true), scenario .. ": missing '" .. part .. "' in\n" .. shown)
    end
    for _, part in ipairs(unwanted) do
        assert(not shown:find(part, 1, true), scenario .. ": must not show '" .. part .. "' in\n" .. shown)
    end
end

local scopedValues = { "Soonest thing", "Open goal" }
local observed = { sections = { mail = { observedAt = now - 120, mails = { { expiresAt = now + 86400 } } } } }

expect("current", text(load(caches(60))),
    { "Soonest thing", "Open goal: Next hint", "First stop", "Advice made 1m ago" }, { "Later thing", "Done goal", "old" })
expect("no advice", text(load({})),
    { "Next due: unknown", "Mail expires: unknown", "Next goal step: unknown", "Route, first stop: unknown",
        "export new advice in the app, then type /reload." }, {})
expect("observed mail without advice", text(load({}, { observed = observed })), { "(inbox seen 2m ago)" }, {})
expect("old advice", text(load(caches(7200))),
    { "Advice is old (made 2h ago)", "unknown (cached export is old)" }, { "Soonest thing", "Open goal", "First stop" })
-- The route export is workspace-wide and names no character, so it stays.
expect("other character", text(load(caches(60), { character = "someone-else" })),
    { "another character", "Next due: unknown", "Next goal step: unknown" }, scopedValues)

-- Every page the window had before is reachable exactly once: as a tab or as a row under More.
local ns = load({})
local reachable = {}
for _, page in ipairs(ns.tabs) do reachable[page] = (reachable[page] or 0) + 1 end
for _, page in ipairs(ns.morePages) do
    reachable[page] = (reachable[page] or 0) + 1
    assert(ns.TabFor(page) == "more", page .. " highlights More")
end
for _, page in ipairs({ "today", "agenda", "shopping", "raidPrep", "sell", "characters", "inventory", "professions",
    "timers", "session", "guide", "settings", "hub", "route", "goals", "craftQueue" }) do
    assert(reachable[page] == 1, page .. " must be reachable exactly once")
end
