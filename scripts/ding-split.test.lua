local root = assert(arg[1], "Expected the addon directory")
local wall = 1700000000

local function setup(adjustCache)
    local ns, events, lines, timers = {}, {}, {}, {}
    local game = { at = 100, level = 33, combat = false, hidden = false }
    local function loadSource(path)
        assert(loadfile(root .. "/" .. path))("ForeverAtlas", ns)
    end
    _G.time = function() return wall end
    _G.GetTime = function() return game.at end
    _G.UnitLevel = function() return game.level end
    _G.InCombatLockdown = function() return game.combat end
    _G.C_Timer = { After = function(_, callback) timers[#timers + 1] = callback end }
    _G.RequestTimePlayed = function() error("Must not request played time") end
    _G.SendChatMessage = function() error("Must not send a chat message") end
    loadSource("Core.lua")
    loadSource("Locales/enUS.lua")

    ns.On = function(event, handle)
        events[event] = events[event] or {}
        table.insert(events[event], handle)
    end
    ns.ObserveEvent = function(_, event, handle) ns.On(event, handle) end
    ns.Observe = function() end
    ns.QueueCategory = function() end
    ns.Enabled = function(key) return key == "identity" or key == "playedTime" end
    ns.Setting = function(key) return key == "hideDingSplit" and game.hidden end
    ns.LiveCharacterKey = function() return "local-character" end
    ns.LiveGameBuild = function() return "12345" end
    ns.Report = function(message) lines[#lines + 1] = message end
    ForeverAtlasDB = { accountToken = "fixture-account" }
    ns.db = ForeverAtlasDB
    ForeverAtlasLevelSplits = {
        schema = 1, generatedAt = wall - 120, expiresAt = wall + 3600,
        scope = { workspaceId = "12345678-0000-4000-8000-123456789012", accountAlias = "fixture-account",
            characterKey = "local-character", build = "12345", market = "level-splits" },
        splits = { { level = 33, bestSeconds = 8520 }, { level = 34, bestSeconds = 60 } },
    }
    if adjustCache then adjustCache(ForeverAtlasLevelSplits) end
    loadSource("Observers/PlayedTime.lua")
    loadSource("Recommendations.lua")
    loadSource("UI/DingSplit.lua")
    local function fire(event, ...)
        for _, handler in ipairs(events[event] or {}) do handler(...) end
    end
    local function tick()
        local callbacks = timers
        timers = {}
        for _, callback in ipairs(callbacks) do callback() end
    end
    return game, lines, fire, tick
end

local game, lines, fire, tick = setup()
fire("TIME_PLAYED_MSG", 9000, 7540)
tick()
game.at, game.combat = 360, true
fire("PLAYER_REGEN_DISABLED")
-- A new-level /played races with the ding while UnitLevel still returns 33.
fire("TIME_PLAYED_MSG", 9260, 0)
fire("PLAYER_LEVEL_UP", 34)
game.level = 34
tick()
game.at = 380
fire("TIME_PLAYED_MSG", 9280, 20)
tick()
game.at = 480
fire("PLAYER_LEVEL_UP", 35)
game.level = 35
assert(#lines == 0, "Dings must not display during combat")
game.combat = false
fire("PLAYER_REGEN_ENABLED")
assert(#lines == 2 and lines[1]:find("≈2h 10m", 1, true) and lines[1]:find("−12m", 1, true)
    and lines[2]:find("+1m", 1, true), "Show both frozen splits after combat, compared against the levels they finished")
game.at = 600
fire("PLAYER_LEVEL_UP", 36)
assert(#lines == 3 and lines[3]:find("≈2m", 1, true),
    "Without a new reading, time a level from when it was seen to start, not from the previous level's reading")

for _, adjustCache in ipairs({
    function(cache) cache.schema = 2 end,
    function(cache) cache.expiresAt = wall end,
    function(cache) cache.scope.characterKey = "different-character" end,
    function(cache) cache.splits[1].characterName = "unexpected-row-field" end,
    function(cache) cache.splits = {} end,
}) do
    game, lines, fire, tick = setup(adjustCache)
    fire("TIME_PLAYED_MSG", 9000, 7540)
    tick()
    game.at = 360
    fire("PLAYER_LEVEL_UP", 34)
    assert(#lines == 1 and lines[1]:find("≈2h 10m", 1, true) and not lines[1]:find("(", 1, true),
        "Without a usable cached best, show only the played split")
end

game, lines, fire, tick = setup()
fire("TIME_PLAYED_MSG", 9000, 7540)
tick()
game.combat = true
fire("PLAYER_LEVEL_UP", 34)
game.hidden, game.combat = true, false
fire("PLAYER_REGEN_ENABLED")
assert(#lines == 0, "Turning the option off must suppress an already queued ding")
print("Ding split behavior verified")
