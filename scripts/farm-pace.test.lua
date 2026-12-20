local root = assert(arg[1], "Expected the addon directory")
local session = { runningSince = 1000, loot = { { itemId = 123, quantity = 1 } }, rawCopper = 0 }
local route = { name = "Lake", bestCopperPerHour = 8000, medianCopperPerHour = 3000 }
local advice
local last
local ns = {
    Panels = {}, db = { sessions = {} },
    ActiveSession = function() return session end, FarmPaceRoutes = function() return { route } end,
    SessionElapsed = function() return 3600 end, Advice = function() return advice end,
    Copper = tostring, Duration = tostring, Age = tostring, ItemLabel = tostring, CharacterLabel = tostring,
    InCombat = function() return false end, RefreshUI = function() end,
}
ns.EndSession = function()
    last, session = session, nil
    last.endedAt, last.runningSince = 4600, nil
    ns.db.sessions = { last }
end
assert(loadfile(root .. "/Locales/enUS.lua"))("ForeverAtlas", ns)
assert(loadfile(root .. "/UI/Session.lua"))("ForeverAtlas", ns)

local actions, count, possibleBest = {}, 0, false
local text = ns.L.sessionPanel
local function ignore() end
local view = { Title = ignore, Text = ignore,
    Secondary = function(message) if message == text.ghostPossibleBest then possibleBest = true end end,
    Action = function(label, action) actions[label] = action end,
    Progress = function() count = count + 1 end }
local draw = ns.Panels.session
advice = { items = { [123] = { marketNetCopper = 6000 } }, scope = { market = "test" }, issuedAt = 1000 }
draw(view)
assert(count == 0, "A route must be selected before showing pace")
assert(actions[string.format(text.ghostRoute, text.ghostNone)])()
draw(view)
assert(actions[route.name])()
route.name = "LAKE"
draw(view)
assert(count == 1, "Known valuation and a case-insensitive route match should show pace")
for _, unavailable in ipairs({ {}, { items = {}, scope = advice.scope, issuedAt = 1000 } }) do
    advice = unavailable.items and unavailable or nil
    count = 0
    draw(view)
    assert(count == 0, "Unknown valuation should hide pace even if a route matches")
end
advice = { items = { [123] = { marketNetCopper = 9000 } }, scope = { market = "test" }, issuedAt = 1000 }
assert(actions[text.finish])()
draw(view)
assert(possibleBest, "Finishing above the realized best should flag a possible record")
session = { runningSince = 4600, loot = last.loot, rawCopper = 0 }
count = 0
draw(view)
assert(count == 0, "The route choice should not carry into a new session")
print("Farm pace behavior verified")
