-- Exercise the real cache reader and tooltip hook with the game APIs stubbed.
local root = assert(arg[1])
local now = 1700000000
_G.time = function() return now end

local function render(schema, bestUse)
    local ns, lines, hook = {}, {}, nil
    local function loadSource(path)
        assert(loadfile(root .. path))("ForeverAtlas", ns)
    end
    loadSource("Core.lua")
    loadSource("Locales/enUS.lua")
    loadSource("UI/Data.lua")
    ForeverAtlasDB = { accountToken = "local-account" }
    ns.db = ForeverAtlasDB
    ns.Enabled = function(key) return key == "identity" end
    ns.LiveCharacterKey = function() return "local-character" end
    ns.LiveGameBuild = function() return "12345" end
    ns.TooltipEnabled = function(key) return key == "tooltipPrices" end
    ns.TooltipDeferral = function() return false end
    ns.QolEnabled = function() return false end
    ForeverAtlasTooltipPrices = {
        schema = schema, generatedAt = now - 120, expiresAt = now + 3600, freshForSeconds = 4 * 3600,
        scope = { workspaceId = "12345678-0000-4000-8000-123456789012", accountAlias = "local-account",
            characterKey = "local-character", build = "12345", market = "test-market" },
        items = { { itemId = 123, copper = 35000, observedAt = now - 3600, source = "own-scan",
            scans = 3, days = 3, warmingUp = false, bestUse = bestUse } },
    }
    loadSource("Recommendations.lua")
    loadSource("UI/Tooltips.lua")
    _G.Enum = { TooltipDataType = { Item = 0 } }
    _G.TooltipDataProcessor = { AddTooltipPostCall = function(_, handle) hook = handle end }
    _G.GameTooltip = { AddLine = function(_, line) lines[#lines + 1] = line end }
    ns.CheckTooltip()
    assert(hook)(GameTooltip, { id = 123 })
    return lines
end

local legacy = render(1)
assert(#legacy == 1 and legacy[1]:find("3g 50s 00c", 1, true), "schema 1 should render its cached price only")
local craft = render(2, { kind = "craft", recipeName = 'Elixir "of" [Insight]', gainCopper = 25000 })
assert(#craft == 2 and craft[1] == legacy[1], "schema 2 should preserve the price line")
assert(craft[2]:find('Elixir "of" [Insight]', 1, true) and craft[2]:find("+2g 50s 00c", 1, true)
    and craft[2]:find("2m ago", 1, true), "craft line should carry the recipe, gain and export age")
for _, kind in ipairs({ "keep-for-goal", "vendor", "sell" }) do
    local lines = render(2, { kind = kind })
    assert(#lines == 2 and lines[1] == legacy[1] and lines[2]:find("2m ago", 1, true),
        "a recognized verdict should add one dated line without changing the price")
end
local future = render(3, { kind = "not-yet-supported" })
assert(#future == 1 and future[1] == legacy[1], "an unknown optional verdict should not hide the cached price")
print("Tooltip price rendering passed for schema 1, 2 and an unknown future verdict")
