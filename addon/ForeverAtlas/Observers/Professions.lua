local _, ns = ...
local tradeOpen, craftOpen = false, false

ns.ObserveEvent("professions", "TRADE_SKILL_SHOW", function() tradeOpen = true end)
ns.ObserveEvent("professions", "TRADE_SKILL_CLOSE", function() tradeOpen = false end)
ns.ObserveEvent("professions", "CRAFT_SHOW", function() craftOpen = true end)
ns.ObserveEvent("professions", "CRAFT_CLOSE", function() craftOpen = false end)
ns.ObserveEvent("professions", "PLAYER_ENTERING_WORLD", function() tradeOpen, craftOpen = false, false end)

local function store(book)
    -- Replace only the profession just observed; do not erase other windows' snapshots.
    local sections = ns.character and ns.character.sections
    if not sections then return end
    if book.rank then
        local skills = { { professionKey = book.professionKey, skill = book.rank, maxSkill = book.maxRank } }
        for _, previous in ipairs(sections.professions and sections.professions.skills or {}) do
            if previous.professionKey ~= book.professionKey and #skills < 16 then skills[#skills + 1] = previous end
        end
        ns.SetSection("professions", { completeness = "partial", skills = skills })
    end
    if not book.recipes then return end
    local books = { book }
    for _, previous in ipairs(sections.recipes and sections.recipes.books or {}) do
        if previous.professionKey ~= book.professionKey and #books < 8 then books[#books + 1] = previous end
    end
    ns.SetSection("recipes", { version = 2, completeness = "partial", books = books }, "professions")
end

local function expiry(remaining, now)
    local seconds = ns.Value(remaining, "number")
    if seconds and seconds >= 0 and seconds <= 2147483647 then
        return ns.Integer(now + math.ceil(seconds), 1, 253402300799)
    end
end

local function captureModern(now, base)
    local trade = C_TradeSkillUI
    if ns.Read(ns.Api(trade, "IsTradeSkillLinked"), "boolean") ~= false
        or ns.Read(ns.Api(trade, "IsTradeSkillGuild"), "boolean") ~= false
        or (ns.Api(trade, "IsNPCCrafting") and ns.Read(ns.Api(trade, "IsNPCCrafting"), "boolean") ~= false) then return end
    local info = ns.Read(base, "table")
    if not info then return end
    local id = ns.Integer(info.skillLineID, 1)
    if not id then return end
    local book = { professionKey = "skill-line:" .. id, observedAt = now, name = ns.Plain(info.professionName, 96),
        rank = ns.Integer(info.skillLevel, 0), maxRank = ns.Integer(info.maxSkillLevel, 1) }
    local ids = ns.Read(ns.Api(trade, "GetAllRecipeIDs"), "table")
    ns.NoteApiReply("recipes", ids ~= nil and #ids > 0)
    local readInfo = ns.Api(trade, "GetRecipeInfo")
    if ids and readInfo then
        local readSchematic = ns.Api(trade, "GetRecipeSchematic")
        local readCooldown = ns.Api(trade, "GetRecipeCooldown")
        local cooldownAnswered, cooldownSampled = false, false
        book.recipes = {}
        for i = 1, math.min(#ids, 1024) do
            local idAtIndex = ns.Integer(ids[i], 1)
            local row = idAtIndex and ns.Read(readInfo, "table", idAtIndex)
            if row and ns.Value(row.learned, "boolean") == true then
                local schematic = ns.Read(readSchematic, "table", idAtIndex, false)
                local cooldown = ns.Read(readCooldown, "number", idAtIndex)
                cooldownSampled = readCooldown ~= nil
                cooldownAnswered = cooldownAnswered or cooldown ~= nil
                book.recipes[#book.recipes + 1] = { recipeId = idAtIndex, name = ns.Plain(row.name, 192),
                    outputItemId = schematic and ns.Integer(schematic.outputItemID, 1),
                    minMade = schematic and ns.Integer(schematic.quantityMin, 1, 1000),
                    maxMade = schematic and ns.Integer(schematic.quantityMax, 1, 1000),
                    readyAt = expiry(cooldown, now) }
                if #book.recipes >= 320 then break end
            end
        end
        if cooldownSampled then ns.NoteApiReply("recipeCooldowns", cooldownAnswered) end
    end
    store(book)
end

local function notLinked(api)
    if type(api) ~= "function" then return true end
    local ok, value = ns.Call(api)
    return ok and not ns.IsSecret(value) and (value == false or value == nil)
end

local colors = { optimal = "orange", medium = "yellow", easy = "green", trivial = "grey" }

local function reagentsFor(api, index)
    local count = ns.Integer(ns.Read(api.reagentCount, "number", index), 0, 32)
    if not count then return end
    local reagents = {}
    for i = 1, count do
        local _, name, _, needed = ns.Call(api.reagentInfo, index, i)
        local link = ns.Read(api.reagentLink, "string", index, i)
        reagents[i] = { itemId = ns.LinkID(link, "item"), count = ns.Integer(needed, 1, 1000), name = ns.Plain(name, 192) }
    end
    return reagents
end

local function storeBands(book, now)
    local sections = ns.character and ns.character.sections
    if not sections or not book.rank or not book.recipes then return end
    local readings = {}
    for _, recipe in ipairs(book.recipes) do
        if recipe.difficulty then
            readings[#readings + 1] = { recipeId = recipe.recipeId, name = recipe.name, color = recipe.difficulty }
        end
    end
    if #readings == 0 then return end
    local _, _, build = ns.Call(GetBuildInfo)
    local scans = { { professionKey = book.professionKey, skill = book.rank, observedAt = now,
        build = ns.Plain(build, 32), readings = readings } }
    local previousSection = sections.recipeBands
    if previousSection and previousSection.version == 1 then
        for _, previous in ipairs(previousSection.scans or {}) do
            if previous.professionKey ~= book.professionKey and #scans < 8 then scans[#scans + 1] = previous end
        end
    end
    ns.SetSection("recipeBands", { version = 1, completeness = "partial", scans = scans }, "professions", now)
end

-- Legacy API candidates only. The Forever return shapes and frame behaviour are not yet verified.
local function ownTradeWindow()
    local linked = ns.Api(C_TradeSkillUI, "IsTradeSkillLinked", IsTradeSkillLinked)
    return linked and notLinked(linked) and notLinked(IsTradeSkillLinked) and notLinked(IsTradeSkillGuild)
        and notLinked(ns.Api(C_TradeSkillUI, "IsTradeSkillGuild")) and notLinked(ns.Api(C_TradeSkillUI, "IsNPCCrafting"))
end

local function captureClassic(now, api, name, rank, maximum, readBands)
    name = ns.Plain(name, 96)
    if not name then return end
    local book = { professionKey = "legacy:" .. name, name = name, observedAt = now,
        rank = ns.Integer(rank, 0), maxRank = ns.Integer(maximum, 1) }
    local count = ns.Integer(ns.Read(api.count, "number"), 0)
    if count and type(api.info) == "function" then
        local seen = {}
        book.recipes = {}
        for i = 1, math.min(count, 600) do
            local recipeName, difficulty = api.readInfo(api.info, i)
            recipeName, difficulty = ns.Plain(recipeName, 192), ns.Value(difficulty, "string")
            if recipeName and difficulty ~= "header" and difficulty ~= "subheader" then
                local link = ns.Read(api.recipeLink, "string", i)
                local id = ns.LinkID(link, "enchant") or ns.LinkID(link, "spell")
                local key = id and ("id:" .. id) or ("name:" .. recipeName)
                if (difficulty or id) and not seen[key] then
                    seen[key] = true
                    local _, minimum, maximumMade = ns.Call(api.numMade, i)
                    book.recipes[#book.recipes + 1] = { recipeId = id, name = recipeName, difficulty = difficulty and colors[difficulty],
                        outputItemId = ns.LinkID(ns.Read(api.itemLink, "string", i), "item"),
                        minMade = ns.Integer(minimum, 1, 1000), maxMade = ns.Integer(maximumMade, 1, 1000),
                        reagents = reagentsFor(api, i), readyAt = expiry(ns.Read(api.cooldown, "number", i), now) }
                    if #book.recipes >= 320 then break end
                end
            end
        end
    end
    store(book)
    if readBands and not ns.InCombat() then storeBands(book, now) end
end

local function readTradeInfo(api, index)
    local _, name, difficulty = ns.Call(api, index)
    return name, difficulty
end

local function readCraftInfo(api, index)
    local _, name, rank, difficulty = ns.Call(api, index)
    name, rank = ns.Plain(name, 96), ns.Plain(rank, 92)
    return name and rank and (name .. " (" .. rank .. ")") or name, difficulty
end

local function capture()
    if not ns.character or not ns.capabilities.professions then return end
    local now = ns.Now()
    if not now then return end
    if tradeOpen then
        local base = ns.Api(C_TradeSkillUI, "GetBaseProfessionInfo")
        if type(GetTradeSkillLine) == "function" and type(GetNumTradeSkills) == "function" then
            if not notLinked(IsTradeSkillLinked) or not notLinked(IsTradeSkillGuild) then return end
            local _, name, rank, maximum = ns.Call(GetTradeSkillLine)
            captureClassic(now, { count = GetNumTradeSkills, info = GetTradeSkillInfo, readInfo = readTradeInfo,
                recipeLink = GetTradeSkillRecipeLink, itemLink = GetTradeSkillItemLink, numMade = GetTradeSkillNumMade,
                reagentCount = GetTradeSkillNumReagents, reagentInfo = GetTradeSkillReagentInfo,
                reagentLink = GetTradeSkillReagentItemLink, cooldown = GetTradeSkillCooldown }, name, rank, maximum, ownTradeWindow())
        elseif base and ns.Api(C_TradeSkillUI, "IsTradeSkillLinked") and ns.Api(C_TradeSkillUI, "IsTradeSkillGuild") then
            captureModern(now, base)
        end
    end
    if craftOpen then
        local _, name, rank, maximum = ns.Call(GetCraftDisplaySkillLine)
        local skillLine = ns.Plain(name, 96)
        name = skillLine or ns.Read(GetCraftName, "string")
        captureClassic(now, { count = GetNumCrafts, info = GetCraftInfo, readInfo = readCraftInfo,
            recipeLink = GetCraftRecipeLink, itemLink = GetCraftItemLink, numMade = GetCraftNumMade,
            reagentCount = GetCraftNumReagents, reagentInfo = GetCraftReagentInfo,
            reagentLink = GetCraftReagentItemLink, cooldown = GetCraftCooldown }, name, rank, maximum,
            skillLine and not tradeOpen and notLinked(ns.Api(C_TradeSkillUI, "IsNPCCrafting")))
    end
end

ns.Capability("professions", function()
    return (ns.Api(C_TradeSkillUI, "GetBaseProfessionInfo") and ns.Api(C_TradeSkillUI, "IsTradeSkillLinked")
        and ns.Api(C_TradeSkillUI, "IsTradeSkillGuild")) or type(GetTradeSkillLine) == "function"
        or type(GetCraftDisplaySkillLine) == "function" or type(GetCraftName) == "function"
end)
ns.Capability("recipes", function()
    return (ns.Api(C_TradeSkillUI, "GetAllRecipeIDs") and ns.Api(C_TradeSkillUI, "GetRecipeInfo"))
        or (type(GetTradeSkillInfo) == "function" and type(GetNumTradeSkills) == "function")
        or (type(GetCraftInfo) == "function" and type(GetNumCrafts) == "function")
end)
ns.Capability("recipeCooldowns", function()
    return ns.Api(C_TradeSkillUI, "GetRecipeCooldown", GetTradeSkillCooldown) or type(GetCraftCooldown) == "function"
end)
ns.Observe("professions", capture, "TRADE_SKILL_SHOW", "TRADE_SKILL_UPDATE", "TRADE_SKILL_LIST_UPDATE", "CRAFT_SHOW", "CRAFT_UPDATE", "SKILL_LINES_CHANGED")
ns.GateScan("professions", function() return tradeOpen or craftOpen end,
    "TRADE_SKILL_CLOSE", "CRAFT_CLOSE", "PLAYER_ENTERING_WORLD")
