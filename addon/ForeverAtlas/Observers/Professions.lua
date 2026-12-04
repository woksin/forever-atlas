local _, ns = ...
local open = false

ns.On("TRADE_SKILL_SHOW", function() open = true end)
ns.On("TRADE_SKILL_CLOSE", function() open = false end)
ns.On("PLAYER_ENTERING_WORLD", function() open = false end)

local function store(skill, book)
    -- Replace only the profession just observed; do not erase other windows' snapshots.
    local sections = ns.character and ns.character.sections
    if not sections then return end
    local skills, books = { skill }, { book }
    local previousSkills = sections.professions and sections.professions.skills or {}
    local previousBooks = sections.recipes and sections.recipes.books or {}
    for _, previous in ipairs(previousSkills) do
        if previous.professionKey ~= skill.professionKey and #skills < 16 then skills[#skills + 1] = previous end
    end
    for _, previous in ipairs(previousBooks) do
        if previous.professionKey ~= skill.professionKey and #books < 8 then books[#books + 1] = previous end
    end
    ns.SetSection("professions", { completeness = "partial", skills = skills })
    if book then ns.SetSection("recipes", { completeness = "partial", books = books }, "professions") end
end

local function recipe(id, output, remaining, now)
    local seconds = ns.Integer(remaining, 0)
    return { recipeId = id, outputItemId = output, readyAt = seconds and now + seconds }
end

local function captureModern(now, base)
    local trade = C_TradeSkillUI
    if ns.Read(ns.Api(trade, "IsTradeSkillLinked"), "boolean") ~= false
        or ns.Read(ns.Api(trade, "IsTradeSkillGuild"), "boolean") ~= false
        or (ns.Api(trade, "IsNPCCrafting") and ns.Read(ns.Api(trade, "IsNPCCrafting"), "boolean") ~= false) then return end
    local info = ns.Read(base, "table")
    if not info then return end
    local id, rank = ns.Integer(info.skillLineID, 1), ns.Integer(info.skillLevel, 0)
    if not id or not rank then return end
    local key = "skill-line:" .. id
    local skill = { professionKey = key, skill = rank, maxSkill = ns.Integer(info.maxSkillLevel, 1) }
    local ids = ns.Read(ns.Api(trade, "GetAllRecipeIDs"), "table")
    local readInfo = ns.Api(trade, "GetRecipeInfo")
    if not ids or not readInfo then store(skill); return end
    local readSchematic = ns.Api(trade, "GetRecipeSchematic")
    local readCooldown = ns.Api(trade, "GetRecipeCooldown")
    local recipes = {}
    for i = 1, math.min(#ids, 1024) do
        local recipeId = ns.Integer(ids[i], 1)
        local row = recipeId and ns.Read(readInfo, "table", recipeId)
        if row and ns.Value(row.learned, "boolean") == true then
            local schematic = ns.Read(readSchematic, "table", recipeId, false)
            local output = schematic and ns.Integer(schematic.outputItemID, 1)
            recipes[#recipes + 1] = recipe(recipeId, output, ns.Read(readCooldown, "number", recipeId), now)
            if #recipes >= 320 then break end
        end
    end
    store(skill, { professionKey = key, observedAt = now, name = ns.Plain(info.professionName, 96), recipes = recipes })
end

local function explicitlyNotLinked(api)
    local ok, linked = ns.Call(api)
    return ok and not ns.IsSecret(linked) and (linked == false or linked == nil)
end

local function captureLegacy(now)
    if not explicitlyNotLinked(IsTradeSkillLinked)
        or (type(IsTradeSkillGuild) == "function" and not explicitlyNotLinked(IsTradeSkillGuild)) then return end
    local ok, name, rank, maximum = ns.Call(GetTradeSkillLine)
    name, rank = ns.Plain(name, 96), ns.Integer(rank, 0)
    if not ok or not name or not rank then return end
    local key = "legacy:" .. name
    local skill = { professionKey = key, skill = rank, maxSkill = ns.Integer(maximum, 1) }
    local count = ns.Integer(ns.Read(GetNumTradeSkills, "number"), 0)
    if not count or type(GetTradeSkillRecipeLink) ~= "function" then store(skill); return end
    local recipes, seen = {}, {}
    for i = 1, math.min(count, 600) do
        local link = ns.Read(GetTradeSkillRecipeLink, "string", i)
        local id = ns.LinkID(link, "enchant") or ns.LinkID(link, "spell")
        if id and not seen[id] then
            seen[id] = true
            local output = ns.LinkID(ns.Read(GetTradeSkillItemLink, "string", i), "item")
            recipes[#recipes + 1] = recipe(id, output, ns.Read(GetTradeSkillCooldown, "number", i), now)
            if #recipes >= 320 then break end
        end
    end
    store(skill, { professionKey = key, observedAt = now, name = name, recipes = recipes })
end

local function capture()
    if not open or not ns.character or not ns.capabilities.professions then return end
    local now = ns.Now()
    if not now then return end
    local base = ns.Api(C_TradeSkillUI, "GetBaseProfessionInfo")
    if base and ns.Api(C_TradeSkillUI, "IsTradeSkillLinked") and ns.Api(C_TradeSkillUI, "IsTradeSkillGuild") then
        captureModern(now, base)
    else
        captureLegacy(now)
    end
end

ns.Capability("professions", function()
    return (ns.Api(C_TradeSkillUI, "GetBaseProfessionInfo") and ns.Api(C_TradeSkillUI, "IsTradeSkillLinked")
        and ns.Api(C_TradeSkillUI, "IsTradeSkillGuild")) or (type(GetTradeSkillLine) == "function" and type(IsTradeSkillLinked) == "function")
end)
ns.Capability("recipes", function()
    return (ns.Api(C_TradeSkillUI, "GetAllRecipeIDs") and ns.Api(C_TradeSkillUI, "GetRecipeInfo"))
        or (type(GetTradeSkillRecipeLink) == "function" and type(GetNumTradeSkills) == "function")
end)
ns.Capability("recipeCooldowns", function()
    return ns.Api(C_TradeSkillUI, "GetRecipeCooldown", GetTradeSkillCooldown)
end)
ns.Observe("professions", capture, "TRADE_SKILL_SHOW", "TRADE_SKILL_UPDATE", "TRADE_SKILL_LIST_UPDATE", "SKILL_LINES_CHANGED")
