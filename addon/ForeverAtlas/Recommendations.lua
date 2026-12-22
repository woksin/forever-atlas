local _, ns = ...
local raw = ForeverAtlasRecommendations
ForeverAtlasRecommendations = nil
local checked, dataset, rejected, expiryScheduled = false, nil, nil, false
local rawAgenda = ForeverAtlasAgenda
ForeverAtlasAgenda = nil
local rawShopping = ForeverAtlasShopping
ForeverAtlasShopping = nil
local rawCraftQueue = ForeverAtlasCraftQueue
ForeverAtlasCraftQueue = nil
local rawRaidPrep = ForeverAtlasRaidPrep
ForeverAtlasRaidPrep = nil
local rawSell = ForeverAtlasSell
ForeverAtlasSell = nil
local rawSellHints = ForeverAtlasSellHints
ForeverAtlasSellHints = nil
local rawOpportunityChecklist = ns.opportunityChecklist
ns.opportunityChecklist = nil
local rawAlsoOn = ForeverAtlasAlsoOn
ForeverAtlasAlsoOn = nil
local rawTooltipPrices = ForeverAtlasTooltipPrices
ForeverAtlasTooltipPrices = nil
local tooltipPriceTrends = ns.Value(ForeverAtlasTooltipPriceTrends, "table")
ForeverAtlasTooltipPriceTrends = nil
if tooltipPriceTrends and getmetatable(tooltipPriceTrends) ~= nil then tooltipPriceTrends = nil end
local rawFarmPace = ForeverAtlasFarmPace
ForeverAtlasFarmPace = nil
local rawLevelSplits = ForeverAtlasLevelSplits
ForeverAtlasLevelSplits = nil
local rawSessionPlan = ForeverAtlasSessionPlan
ForeverAtlasSessionPlan = nil
local rawMail = ForeverAtlasMail
ForeverAtlasMail = nil
local rawRoute = ForeverAtlasRoute
ForeverAtlasRoute = nil
local rawTargets = ForeverAtlasTargets
ForeverAtlasTargets = nil
local rawGoals = ForeverAtlasGoals
ForeverAtlasGoals = nil

local function shape(value, keys)
    value = ns.Value(value, "table")
    if not value or getmetatable(value) ~= nil then return end
    for key in pairs(value) do
        if not keys[key] then return end
    end
    return value
end

local function array(value, maximum, validate)
    value = ns.Value(value, "table")
    if not value or getmetatable(value) ~= nil then return end
    local count, last = 0, 0
    for key, row in pairs(value) do
        if not ns.Integer(key, 1, maximum) or not validate(row) then return end
        count, last = count + 1, math.max(last, key)
    end
    if count == last then return value end
end

local function text(row, key, limit, optional)
    local value = row[key]
    if ns.IsSecret(value) then return false end
    return (optional and value == nil) or ns.Plain(value, limit) ~= nil
end

local function code(value, limit)
    value = ns.Plain(value, limit or 64)
    return value and value:match("^[A-Za-z0-9_%-]+$")
end

local function optionalInt(row, field, minimum, maximum)
    local value = row[field]
    if ns.IsSecret(value) then return false end
    return value == nil or ns.Integer(value, minimum, maximum) ~= nil
end

local confidence = { low = true, medium = true, high = true }
local function hasConfidence(value)
    value = ns.Value(value, "string")
    return value and confidence[value]
end

local actionKeys = { title = true, reasonCode = true, reason = true, prerequisite = true, confidence = true,
    assumption = true, alternative = true }
local function validAction(row)
    return shape(row, actionKeys) and text(row, "title", 96) and code(row.reasonCode) and text(row, "reason", 240)
        and text(row, "prerequisite", 160, true) and hasConfidence(row.confidence)
        and text(row, "assumption", 160, true) and text(row, "alternative", 160, true)
end

local stepKeys = { id = true, title = true, itemId = true, quantity = true, prerequisite = true }
local function validStep(row)
    return shape(row, stepKeys) and code(row.id) and text(row, "title", 96)
        and optionalInt(row, "itemId", 1, 2147483647) and optionalInt(row, "quantity", 1, 100000)
        and (row.itemId ~= nil) == (row.quantity ~= nil) and text(row, "prerequisite", 160, true)
end

local itemKeys = { vendorCopper = true, marketNetCopper = true, disenchantCopper = true,
    transfer = true, reservation = true, upgrade = true, upgradeConfidence = true }
local function validItem(row)
    return shape(row, itemKeys) and optionalInt(row, "vendorCopper", 0, 2147483647)
        and optionalInt(row, "marketNetCopper", -2147483648, 2147483647) and optionalInt(row, "disenchantCopper", 0, 2147483647)
        and text(row, "transfer", 140, true) and text(row, "reservation", 140, true)
        and text(row, "upgrade", 140, true) and ((row.upgrade == nil and row.upgradeConfidence == nil)
            or (row.upgrade ~= nil and hasConfidence(row.upgradeConfidence)))
end

-- Control, format (including bidi), and line/paragraph separator ranges outside ASCII.
local unsafeTextRanges = {
    { 0x7F, 0x9F }, { 0xAD, 0xAD }, { 0x600, 0x605 }, { 0x61C, 0x61C }, { 0x6DD, 0x6DD },
    { 0x70F, 0x70F }, { 0x890, 0x891 }, { 0x8E2, 0x8E2 }, { 0x180E, 0x180E }, { 0x200B, 0x200F },
    { 0x2028, 0x202E }, { 0x2060, 0x206F }, { 0xFEFF, 0xFEFF }, { 0xFFF9, 0xFFFB },
    { 0x110BD, 0x110BD }, { 0x110CD, 0x110CD }, { 0x13430, 0x1343F }, { 0x1BCA0, 0x1BCA3 },
    { 0x1D173, 0x1D17A }, { 0xE0000, 0xE007F },
}
local function unsafeText(point)
    if point < 0x20 or point == 0x7C then return true end
    if point < 0x7F then return false end
    if (point >= 0xE000 and point <= 0xF8FF) or point >= 0xF0000
        or (point >= 0xFDD0 and point <= 0xFDEF) or point % 0x10000 >= 0xFFFE then return true end
    for _, range in ipairs(unsafeTextRanges) do
        if point < range[1] then break end
        if point <= range[2] then return true end
    end
    return false
end

local function connectorText(value, limit, allowEmpty)
    -- Connector counts UTF-16 code units; Lua receives the encoded UTF-8 bytes.
    value = ns.Value(value, "string")
    if not value or #value > limit * 3 then return false end
    if #value == 0 then return allowEmpty == true end
    local index, units, nonblank = 1, 0, false
    while index <= #value do
        local lead = value:byte(index)
        local point, tails, minimum
        if lead < 0x80 then point, tails, minimum = lead, 0, 0
        elseif lead >= 0xC2 and lead <= 0xDF then point, tails, minimum = lead - 0xC0, 1, 0x80
        elseif lead >= 0xE0 and lead <= 0xEF then point, tails, minimum = lead - 0xE0, 2, 0x800
        elseif lead >= 0xF0 and lead <= 0xF4 then point, tails, minimum = lead - 0xF0, 3, 0x10000
        else return false end
        for offset = 1, tails do
            local byte = value:byte(index + offset)
            if not byte or byte < 0x80 or byte > 0xBF then return false end
            point = point * 0x40 + byte - 0x80
        end
        if point < minimum or point > 0x10FFFF or (point >= 0xD800 and point <= 0xDFFF)
            or unsafeText(point) then return false end
        units = units + (point < 0x10000 and 1 or 2)
        if units > limit then return false end
        if point ~= 0x20 and point ~= 0xA0 and point ~= 0x1680 and (point < 0x2000 or point > 0x200A)
            and point ~= 0x202F and point ~= 0x205F and point ~= 0x3000 then nonblank = true end
        index = index + tails + 1
    end
    return nonblank
end

local function workspaceId(value)
    value = ns.Value(value, "string")
    if not value or #value ~= 36 or value == "00000000-0000-0000-0000-000000000000" then return false end
    local a, b, c, d, e = value:match("^(%x+)%-(%x+)%-(%x+)%-(%x+)%-(%x+)$")
    return a and #a == 8 and #b == 4 and #c == 4 and #d == 4 and #e == 12
end

local recommendationKeys = { itemId = true, title = true, note = true, copper = true, reasonCode = true }
local function validRecommendation(row)
    return shape(row, recommendationKeys) and ns.Integer(row.itemId, 1) and connectorText(row.title, 180)
        and not ns.IsSecret(row.note) and (row.note == nil or connectorText(row.note, 600, true))
        and optionalInt(row, "copper", 0, 9007199254740991)
        and not ns.IsSecret(row.reasonCode) and (row.reasonCode == nil or code(row.reasonCode, 32))
end

local connectorKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, items = true }
local connectorScopeKeys = { workspaceId = true, accountAlias = true, characterKey = true, market = true, build = true }
local function validateConnectorHeader(data, maxLifetime)
    local scope = shape(data.scope, connectorScopeKeys)
    if not scope or not workspaceId(scope.workspaceId) or not connectorText(scope.accountAlias, 120)
        or not connectorText(scope.characterKey, 120) or not connectorText(scope.market, 120)
        or not connectorText(scope.build, 40) then return nil, ns.L.adviceReasons.invalidScope end
    local generated, expires = ns.Integer(data.generatedAt, 1, 253402300799), ns.Integer(data.expiresAt, 1, 253402300799)
    if not generated or not expires or expires <= generated or expires - generated > (maxLifetime or 7 * 86400) then
        return nil, ns.L.adviceReasons.invalidTimestamps
    end
    return true
end

local function validateConnector(data, validRow, maxItems, maxLifetime)
    if not shape(data, connectorKeys) then return nil, ns.L.adviceReasons.unsupportedSchema end
    local valid, reason = validateConnectorHeader(data, maxLifetime)
    if not valid then return nil, reason end
    if not array(data.items, maxItems or 200, validRow) then return nil, ns.L.adviceReasons.invalidContent end
    return data
end

local routeKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, waypoints = true }
local routeScopeKeys = { workspaceId = true }
local waypointKeys = { mapId = true, x = true, y = true, label = true }
local function normalized(value)
    value = ns.Value(value, "number")
    return value and value >= 0 and value <= 1
end

local function validWaypoint(row)
    if not shape(row, waypointKeys) or not ns.Integer(row.mapId, 1)
        or not normalized(row.x) or not normalized(row.y) then return false end
    local label = ns.Plain(row.label, 96)
    return label and not label:find("[^ -~]")
end

local function validateRoute(raw)
    local data = shape(raw, routeKeys)
    if not data or not ns.Integer(data.schema, 1, 1) then return end
    local scope = shape(data.scope, routeScopeKeys)
    if not scope or not workspaceId(scope.workspaceId) then return end
    local generated = ns.Integer(data.generatedAt, 1, 253402300799)
    local expires = ns.Integer(data.expiresAt, 1, 253402300799)
    if not generated or not expires or expires <= generated or expires - generated > 86400 then return end
    if array(data.waypoints, 300, validWaypoint) and #data.waypoints > 0 then return data end
end

local rootKeys = { schema = true, scope = true, issuedAt = true, expiresAt = true, importedAt = true,
    source = true, model = true, planId = true, actions = true, steps = true, items = true }
local scopeKeys = { accountToken = true, characterKey = true, market = true, gameBuild = true }
local function validate()
    local data = ns.Value(raw, "table")
    if not data or getmetatable(data) ~= nil or ns.Integer(data.schema, 1, 1) ~= 1 then
        return nil, ns.L.adviceReasons.unsupportedSchema
    end
    if next(data) == "schema" and next(data, "schema") == nil then return nil, ns.L.adviceReasons.none end
    if data.generatedAt ~= nil then return validateConnector(data, validRecommendation) end
    if not shape(data, rootKeys) then return nil, ns.L.adviceReasons.unsupportedSchema end
    local scope = shape(data.scope, scopeKeys)
    if not scope or not text(scope, "accountToken", 128) or not text(scope, "characterKey", 128)
        or not text(scope, "gameBuild", 80) or not text(scope, "market", 96) then return nil, ns.L.adviceReasons.invalidScope end
    local issued, expires = ns.Integer(data.issuedAt, 1, 253402300799), ns.Integer(data.expiresAt, 1, 253402300799)
    if not issued or not expires or expires <= issued or expires - issued > 30 * 86400
        or not optionalInt(data, "importedAt", 1, issued) then return nil, ns.L.adviceReasons.invalidTimestamps end
    if not text(data, "source", 96) or not text(data, "model", 48) or not code(data.planId)
        or not array(data.actions, 12, validAction) or not array(data.steps, 60, validStep) then return nil, ns.L.adviceReasons.invalidContent end
    local ids = {}
    for _, step in ipairs(data.steps) do
        if ids[step.id] then return nil, ns.L.adviceReasons.duplicateStep end
        ids[step.id] = true
    end
    local items = ns.Value(data.items, "table")
    if not items or getmetatable(items) ~= nil then return nil, ns.L.adviceReasons.invalidItemCache end
    local count = 0
    for itemId, row in pairs(items) do
        count = count + 1
        if count > 1000 or not ns.Integer(itemId, 1) or not validItem(row) then return nil, ns.L.adviceReasons.invalidItemCache end
    end
    return data
end

local function connectorScopeProblem(scope, selectedCharacterKey, matchesCharacter)
    -- The client loads SavedVariables for the active account. Import preserves the token and build,
    -- and Today emits the original character key (not its imported digest).
    local db = ns.Value(ForeverAtlasDB, "table")
    local account = db and db == ns.db and ns.Enabled("identity") and ns.Plain(db.accountToken, 128)
    local character = account and ns.LiveCharacterKey()
    local build = character and ns.LiveGameBuild()
    if not build then return ns.L.adviceReasons.scopeUnavailable end
    local key = selectedCharacterKey or character
    if scope.accountAlias ~= account or scope.build ~= build
        or (matchesCharacter and not matchesCharacter(key)) or (not matchesCharacter and scope.characterKey ~= key) then
        return ns.L.adviceReasons.scopeMismatch
    end
end

local cacheSummaries = {}
local function readCache(key, raw, validateCache, scopeProblem)
    local data, unavailable = nil, "missing"
    local function state(characterKey)
        if raw ~= nil then
            local value = ns.Value(raw, "table")
            local empty = value and getmetatable(value) == nil and next(value) == "schema" and next(value, "schema") == nil
                and ns.Integer(value.schema, 1, key == "tooltipPrices" and 2147483647 or 1)
            if not empty then
                local ok, validated = pcall(validateCache, raw)
                if ok then data = validated end
                unavailable = "invalid"
            end
            raw = nil
        end
        if not data then return unavailable end
        if scopeProblem and scopeProblem(data.scope, characterKey, data) then return "scope" end
        local now = ns.Now()
        if not now then return "clock", nil, data end
        if now < data.generatedAt then return "future", now, data end
        if now >= data.expiresAt then return "expired", now, data end
        return "ready", now, data
    end
    cacheSummaries[key] = function()
        local status, _, matched = state()
        -- Never expose metadata when a login-scoped cache does not match.
        if matched then return status, matched.generatedAt, matched.expiresAt end
        return status
    end
    return function()
        local status, now, matched = state()
        if status == "ready" then return matched, now end
    end, state
end

local function scopedCache(key, raw, validateCache)
    return readCache(key, raw, validateCache, function(scope, characterKey)
        return connectorScopeProblem(scope, characterKey)
    end)
end

-- Route exports are workspace-only and carry no character scope to match in the client.
local readRoute = readCache("route", rawRoute, validateRoute)
rawRoute = nil
function ns.CachedRoute()
    local data = readRoute()
    if data then return data end
end

function ns.CacheSummary(key)
    local summary = cacheSummaries[key]
    if summary then return summary() end
end

local function scopedAdvice(includeRecommendations)
    if not checked then
        checked = true
        if raw == nil then
            rejected = ns.L.adviceReasons.none
        else
            local ok, value, reason = pcall(validate)
            if ok then dataset, rejected = value, reason else rejected = ns.L.adviceReasons.invalidContent end
        end
        raw = nil
    end
    if not dataset then return nil, rejected end
    local scope = dataset.scope
    if dataset.generatedAt then
        if not includeRecommendations then return nil, ns.L.adviceReasons.noGuideSteps end
        local problem = connectorScopeProblem(scope)
        if problem then return nil, problem end
    elseif not ns.db or not ns.Enabled("identity") or scope.accountToken ~= ns.db.accountToken
        or scope.characterKey ~= ns.characterKey or scope.gameBuild == "Unknown" or scope.gameBuild ~= ns.db.gameBuild then
        return nil, ns.L.adviceReasons.scopeMismatch
    end
    return dataset
end

local function advice(includeRecommendations)
    local data, reason = scopedAdvice(includeRecommendations)
    if not data then return nil, reason end
    local now = ns.Now()
    if not now or (data.generatedAt or data.issuedAt) > now then return nil, ns.L.adviceReasons.clockUnavailable end
    if data.expiresAt <= now then return nil, ns.L.adviceReasons.expired end
    if not data.generatedAt and not expiryScheduled then
        expiryScheduled = ns.Call(ns.Api(C_Timer, "After"), data.expiresAt - now + 1, function()
            if ns.RefreshUI then ns.RefreshUI() end
        end)
    end
    return data
end

-- Guide and pricing readers use only the original scoped plan shape.
function ns.Advice() return advice(false) end
function ns.TodayAdvice() return advice(true) end

-- Broker reader: for an expired, matching export, expose the generation time but not its items.
function ns.CachedRecommendations()
    local data = scopedAdvice(true)
    if not data or not data.generatedAt then return end
    local now = ns.Now()
    if not now or now < data.generatedAt then return end
    if now >= data.expiresAt then return nil, now, data.generatedAt end
    return data, now
end

local agendaKeys = { kind = true, label = true, at = true, status = true, source = true }
local agendaStatuses = {
    ["timer-due"] = { ["not-ready"] = true },
    ["profession-cooldown"] = { ["not-ready"] = true },
    ["lockout-reset"] = { locked = true },
    ["mail-expiry"] = { upcoming = true, stale = true },
    reminder = { upcoming = true, snoozed = true },
    ["gold-goal"] = { scheduled = true },
}

local agendaV2Keys = { schema = true, scope = true, generatedAt = true, expiresAt = true, items = true, characters = true, encounterPrep = true }
local agendaV2ItemKeys = { kind = true, label = true, at = true, status = true, source = true, characterDigest = true, evidenceAt = true }
local agendaCharacterKeys = { digest = true, name = true, checklist = true }
local checklistKeys = { kind = true, stale = true, evidenceAt = true, label = true, at = true, free = true, total = true }
local labelledChecklist = { cooldown = true, ["cooldown-inferred"] = true, timer = true, ["timer-inferred"] = true,
    reminder = true, today = true, ["today-verify"] = true }
local agendaCharacters = {}

local function isDigest(value)
    value = ns.Value(value, "string")
    return value and #value == 32 and value:match("^[0-9a-f]+$")
end

local function validChecklist(row, generated)
    if not shape(row, checklistKeys) or ns.Value(row.stale, "boolean") == nil or not optionalInt(row, "evidenceAt", 1, generated) then return end
    local kind = code(row.kind, 32)
    if kind and labelledChecklist[kind] then
        return connectorText(row.label, 180) and row.at == nil and row.free == nil and row.total == nil
    end
    if row.label ~= nil then return end
    if kind == "bags" then
        local total = ns.Integer(row.total, 1, 3840)
        return total and ns.Integer(row.free, 0, total) and row.at == nil
    end
    if row.free ~= nil or row.total ~= nil then return end
    if kind == "mail" then return ns.Integer(row.at, 1, 253402300799) end
    return (kind == "repair" or kind == "bags-unknown") and row.at == nil
end

local function validateAgenda(raw)
    local data = ns.Value(raw, "table")
    if not data or not ns.Integer(data.schema, 1, 2) then return end
    local v2 = data.schema == 2
    if not shape(data, v2 and agendaV2Keys or connectorKeys) or not validateConnectorHeader(data)
        or data.scope.market ~= "agenda" then return end
    if ns.IsSecret(data.encounterPrep) or (data.encounterPrep ~= nil and not connectorText(data.encounterPrep, 120)) then return end
    local byDigest, rows = {}, 0
    if v2 then
        if not ns.CharacterDigest or not array(data.characters, 200, function(character)
            if not shape(character, agendaCharacterKeys) or not isDigest(character.digest) or byDigest[character.digest]
                or not connectorText(character.name, 120) or not array(character.checklist, 8, function(row)
                    return validChecklist(row, data.generatedAt)
                end) then return end
            rows = rows + #character.checklist
            byDigest[character.digest] = character
            return rows <= 100
        end) or not byDigest[ns.CharacterDigest(data.scope.characterKey)] then return end
    end
    if not array(data.items, 200 - rows, function(row)
        if not shape(row, v2 and agendaV2ItemKeys or agendaKeys) then return end
        local kind, status = code(row.kind, 32), code(row.status, 32)
        local statuses = kind and agendaStatuses[kind]
        if not (statuses and status and statuses[status] and ns.Integer(row.at, data.generatedAt + 1, 253402300799)
            and connectorText(row.label, 180) and connectorText(row.source, 120)) then return end
        if not v2 then return kind ~= "timer-due" end
        if not optionalInt(row, "evidenceAt", 1, data.generatedAt) then return end
        if row.characterDigest == nil then return kind == "reminder" or kind == "gold-goal" end
        return isDigest(row.characterDigest) and byDigest[row.characterDigest] ~= nil
    end) then return end
    agendaCharacters = byDigest
    return data
end

local function agendaScope(scope, characterKey, data)
    local matches
    if data.schema == 2 then matches = function(key) return agendaCharacters[ns.CharacterDigest(key)] ~= nil end end
    return connectorScopeProblem(scope, characterKey, matches)
end

local readAgenda, agendaState = readCache("agenda", rawAgenda, validateAgenda, agendaScope)
rawAgenda = nil

local function characterAgenda(data, key)
    if data.schema == 1 then return data end
    local digest = ns.CharacterDigest(key or ns.LiveCharacterKey())
    local character = agendaCharacters[digest]
    if not character then return end
    local items = {}
    for _, row in ipairs(data.items) do
        if not row.characterDigest or row.characterDigest == digest then items[#items + 1] = row end
    end
    return { generatedAt = data.generatedAt, expiresAt = data.expiresAt, items = items, checklist = character.checklist }
end

function ns.CachedAgenda()
    local data, now = readAgenda()
    if data then return characterAgenda(data), now end
end

function ns.AgendaOverview()
    local data, now = readAgenda()
    return data, now, agendaCharacters
end

-- Only the explicit due command can inspect a named local character or expired Agenda rows.
function ns.AgendaForDue(characterKey)
    local status, now, matched = agendaState(characterKey)
    if status == "ready" or status == "expired" then return characterAgenda(matched, characterKey), now end
end

local tooltipPriceHeader = { schema = true, scope = true, generatedAt = true, expiresAt = true, freshForSeconds = true, items = true, lastTrades = true }
local tooltipPriceKeys = { itemId = true, copper = true, observedAt = true, source = true, scans = true, days = true, warmingUp = true,
    bestUse = true }
local tooltipBestUseKeys = { kind = true, recipeName = true, gainCopper = true }

local function tooltipBestUse(value)
    local use = shape(value, tooltipBestUseKeys)
    local kind = use and ns.Value(use.kind, "string")
    if kind == "craft" and connectorText(use.recipeName, 120) and ns.Integer(use.gainCopper, 1, 9007199254740991) then
        return use
    end
    if (kind == "keep-for-goal" or kind == "vendor" or kind == "sell") and use.recipeName == nil and use.gainCopper == nil then
        return use
    end
end
local lastTradeKeys = { itemId = true, unitCopper = true, kind = true, recordedAt = true }
local tooltipPricesById, lastTradesById

local function indexLastTrades(rows, generatedAt)
    local index = {}
    if ns.IsSecret(rows) then return end
    if rows == nil then return index end
    if not array(rows, 1000, function(row)
        if not shape(row, lastTradeKeys) then return end
        local id, kind = ns.Integer(row.itemId, 1), code(row.kind, 6)
        if not id or index[id] or (kind ~= "sold" and kind ~= "bought")
            or not ns.Integer(row.unitCopper, 1, 9007199254740991) or not ns.Integer(row.recordedAt, 1, generatedAt) then return end
        index[id] = row
        return true
    end) then return end
    return index
end

local function validateTooltipPrices(raw)
    local data = shape(raw, tooltipPriceHeader)
    if not data or not ns.Integer(data.schema, 1, 2147483647) or not validateConnectorHeader(data) then return end
    local freshness = ns.Integer(data.freshForSeconds, 0, 8 * 3600)
    if not freshness or freshness % 3600 ~= 0 then return end
    local index = {}
    if not array(data.items, 1000, function(row)
        if not shape(row, tooltipPriceKeys) then return end
        local id, source = ns.Integer(row.itemId, 1), code(row.source, 32)
        local scans, days = ns.Integer(row.scans, 0), ns.Integer(row.days, 0)
        local warming = ns.Value(row.warmingUp, "boolean")
        if not id or index[id] or source ~= "own-scan" or not scans or not days or warming == nil
            or (scans == 0) ~= (days == 0) or (not warming and (scans < 3 or days < 3))
            or not ns.Integer(row.copper, 1, 9007199254740991) or not ns.Integer(row.observedAt, 1, data.generatedAt) then return end
        index[id] = row
        return true
    end) then return end
    local lastTrades = indexLastTrades(data.lastTrades, data.generatedAt)
    if not lastTrades then return end
    tooltipPricesById, lastTradesById = index, lastTrades
    return data
end

local readTooltipPrices = scopedCache("tooltipPrices", rawTooltipPrices, validateTooltipPrices)
rawTooltipPrices = nil

function ns.CachedTooltipPrice(itemId)
    local data = readTooltipPrices()
    if not data then return end
    local row = tooltipPricesById[itemId]
    local use = row and data.schema >= 2 and tooltipBestUse(row.bestUse)
    local trend = row and data.schema >= 3 and tooltipPriceTrends and ns.Integer(tooltipPriceTrends[itemId], -1, 1)
    return row, data.freshForSeconds, use, data.generatedAt, trend
end

function ns.CachedLastTrade(itemId)
    local data, now = readTooltipPrices()
    if data then return lastTradesById[itemId], now end
end

local farmPaceKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, routes = true }
local farmPaceRowKeys = { name = true, bestCopperPerHour = true, medianCopperPerHour = true }
local maxSafeInteger = 9007199254740991

local function validateFarmPace(raw)
    local data = shape(raw, farmPaceKeys)
    if not data or not ns.Integer(data.schema, 1, 1) or not validateConnectorHeader(data, 86400)
        or data.scope.market ~= "farm-pace" then return end
    local seen = {}
    if not array(data.routes, 106, function(row)
        if not shape(row, farmPaceRowKeys) or not connectorText(row.name, 80) then return end
        local key = row.name:lower()
        local best = ns.Integer(row.bestCopperPerHour, -maxSafeInteger, maxSafeInteger)
        if seen[key] or not best or not ns.Integer(row.medianCopperPerHour, -maxSafeInteger, best) then return end
        seen[key] = true
        return true
    end) then return end
    return data
end

local readFarmPace = scopedCache("farmPace", rawFarmPace, validateFarmPace)
rawFarmPace = nil

local levelSplitsKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, splits = true }
local splitKeys = { level = true, bestSeconds = true }
local bestByLevel

local function validateLevelSplits(raw)
    local data = shape(raw, levelSplitsKeys)
    if not data or not ns.Integer(data.schema, 1, 1) or not validateConnectorHeader(data, 86400)
        or data.scope.market ~= "level-splits" then return end
    local index = {}
    if not array(data.splits, 1000, function(row)
        if not shape(row, splitKeys) then return end
        local level, best = ns.Integer(row.level, 1, 1000), ns.Integer(row.bestSeconds, 0, maxSafeInteger)
        if not level or not best or index[level] then return end
        index[level] = best
        return true
    end) then return end
    bestByLevel = index
    return data
end

local readLevelSplits = scopedCache("levelSplits", rawLevelSplits, validateLevelSplits)
rawLevelSplits = nil

function ns.CachedBestLevelSplit(level)
    if readLevelSplits() then return bestByLevel[level] end
end

function ns.FarmPaceRoutes()
    local data = readFarmPace()
    if data then return data.routes end
end

local sessionPlanKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, steps = true }
local sessionPlanStepKeys = { title = true, startMinute = true, minutes = true }
local function validateSessionPlan(raw)
    local data = shape(raw, sessionPlanKeys)
    if not data or not ns.Integer(data.schema, 1, 1) or not validateConnectorHeader(data, 21600) then return end
    local previous = 0
    if array(data.steps, 8, function(row)
        if not shape(row, sessionPlanStepKeys) or not connectorText(row.title, 80) then return end
        local start = ns.Integer(row.startMinute, previous, 1439)
        if not start or not ns.Integer(row.minutes, 1, 1440 - start) then return end
        previous = start
        return true
    end) and #data.steps > 0 then return data end
end

local _, sessionPlanState = scopedCache("sessionPlan", rawSessionPlan, validateSessionPlan)
rawSessionPlan = nil

function ns.CachedSessionPlan()
    local status, _, data = sessionPlanState()
    return status == "ready" and data.steps or nil, status
end

local shoppingKeys = { itemId = true, name = true, quantity = true, observedQuantity = true, observedBagQuantity = true,
    maxUnitPriceCopper = true, source = true }
local shoppingSources = { ["workshop-character"] = true, ["workshop-workspace"] = true }

local function validateShopping(raw)
    local data = shape(raw, connectorKeys)
    if not data or ns.Integer(data.schema, 1, 1) ~= 1 then return end
    local seen = {}
    local valid = validateConnector(data, function(row)
        if not shape(row, shoppingKeys) then return false end
        local id = ns.Integer(row.itemId, 1)
        local observed = ns.Integer(row.observedQuantity, 0, maxSafeInteger)
        local source = code(row.source, 32)
        if not id or seen[id] or not observed or not source or not shoppingSources[source]
            or not connectorText(row.name, 180) or not ns.Integer(row.quantity, 1, maxSafeInteger)
            or not optionalInt(row, "observedBagQuantity", 0, observed)
            or not optionalInt(row, "maxUnitPriceCopper", 0, maxSafeInteger) then return false end
        seen[id] = true
        return true
    end, 300, 6 * 3600)
    if valid and valid.scope.market == "shopping" then return valid end
end

local readShopping = scopedCache("shopping", rawShopping, validateShopping)
rawShopping = nil
function ns.CachedShopping()
    local data = readShopping()
    if data then return data end
end

local craftQueueKeys = { recipeId = true, name = true, crafts = true, intermediate = true, itemId = true, units = true }
local function validateCraftQueue(raw)
    local data = shape(raw, connectorKeys)
    if not data or ns.Integer(data.schema, 1, 1) ~= 1 then return end
    local valid = validateConnector(data, function(row)
        return shape(row, craftQueueKeys) and ns.Integer(row.recipeId, 1, 2147483647)
            and connectorText(row.name, 120, true) and ns.Integer(row.crafts, 1, 1000000000000)
            and not ns.IsSecret(row.intermediate) and type(row.intermediate) == "boolean"
            and optionalInt(row, "itemId", 1, 2147483647) and optionalInt(row, "units", 1, 1000000000000)
            and ((row.itemId == nil) == (row.units == nil))
    end, 128, 6 * 3600)
    if not valid or valid.scope.market ~= "craft-queue" then return end
    local seenFinal = false
    for _, row in ipairs(valid.items) do
        if seenFinal and row.intermediate then return end
        seenFinal = seenFinal or not row.intermediate
    end
    return valid
end

local readCraftQueue = scopedCache("craftQueue", rawCraftQueue, validateCraftQueue)
rawCraftQueue = nil
function ns.CachedCraftQueue() return readCraftQueue() end

local sellKeys = {
    { itemId = true, name = true, quantity = true, action = true, unitCopper = true },
    { itemId = true, name = true, quantity = true, action = true, unitCopper = true, reason = true, reasonCode = true },
    { itemId = true, name = true, quantity = true, action = true, unitCopper = true, reason = true, reasonCode = true,
        stackSize = true, durationHours = true },
}
local sellCodes = {
    post = { ["fresh-ask"] = true },
    vendor = { ["no-supply"] = true, ["beats-net"] = true, ["beats-upper-bound"] = true },
}

local function noPostingRule(row)
    return not ns.IsSecret(row.stackSize) and row.stackSize == nil
        and not ns.IsSecret(row.durationHours) and row.durationHours == nil
end

local function validSellDecision(row, schema, action)
    if action == "keep" then
        return schema >= 2 and not ns.IsSecret(row.unitCopper) and row.unitCopper == nil
            and connectorText(row.reason, 120) and not ns.IsSecret(row.reasonCode) and row.reasonCode == nil
            and noPostingRule(row)
    end
    local codes = action and sellCodes[action]
    if not codes or not ns.Integer(row.unitCopper, 1, maxSafeInteger) then return false end
    if schema == 1 then return true end
    local reasonCode = code(row.reasonCode, 32)
    if not reasonCode or ns.IsSecret(row.reason) or row.reason ~= nil then return false end
    if schema == 3 and action == "post" and (reasonCode == "rule-ask" or reasonCode == "rule-normal") then
        local stack = ns.Integer(row.stackSize, 1, 10000)
        return stack and ns.Integer(row.durationHours, 1, 168) and row.quantity % stack == 0
    end
    return codes[reasonCode] and noPostingRule(row)
end

local function validateSell(raw)
    local data = shape(raw, connectorKeys)
    local schema = data and ns.Integer(data.schema, 1, 3)
    if not schema then return end
    local seen = {}
    local valid = validateConnector(data, function(row)
        if not shape(row, sellKeys[schema]) then return false end
        local id = ns.Integer(row.itemId, 1, 2147483647)
        local action = code(row.action, 6)
        if not id or not connectorText(row.name, 180) or not ns.Integer(row.quantity, 1, maxSafeInteger)
            or not validSellDecision(row, schema, action) then return false end
        local key = action .. ":" .. id
        if seen[key] then return false end
        seen[key] = true
        return true
    end, 300, 6 * 3600)
    if valid and valid.scope.market == "sell" then return valid end
end

local readSell = scopedCache("sell", rawSell, validateSell)
rawSell = nil
function ns.CachedSell()
    local data = readSell()
    if data then return data end
end

local sellHintKeys = { itemId = true, band = true, sellThrough = true, sampleSize = true }
local sellHintBands = { below = true, near = true, above = true }
local sellHintsById = {}

local function validateSellHints(raw)
    local index = {}
    local data = validateConnector(raw, function(row)
        if not shape(row, sellHintKeys) then return false end
        local id = ns.Integer(row.itemId, 1)
        local band = code(row.band, 5)
        local rate = ns.Value(row.sellThrough, "number")
        if not id or index[id] or not band or not sellHintBands[band]
            or not (rate and rate > 0 and rate <= 1) or not ns.Integer(row.sampleSize, 10) then return false end
        index[id] = row
        return true
    end, 100, 6 * 3600)
    if not data or data.schema ~= 1 or data.scope.market ~= "sell-hints" then return end
    sellHintsById = index
    return data
end

ns.CachedSellHints = scopedCache("sellHints", rawSellHints, validateSellHints)
rawSellHints = nil
function ns.CachedSellHint(itemId)
    local data = ns.CachedSellHints()
    if data then return sellHintsById[itemId], data.generatedAt end
end

local checklistKeys = { planId = true, itemId = true, units = true, expiresAt = true, evidenceAgeBand = true, maxUnitPrice = true }
local checklistPriceKeys = { totalCopper = true, units = true }
local checklistBands = { ["under-hour"] = true, ["under-day"] = true, ["day-or-more"] = true }
local function validChecklistPrice(value, units)
    if ns.IsSecret(value) then return false end
    return value == nil or (shape(value, checklistPriceKeys) and ns.Integer(value.totalCopper, 1, 9007199254740991)
        and ns.Integer(value.units, 1, units))
end

local function validateOpportunityChecklist(raw)
    local seen = {}
    local data = validateConnector(raw, function(row)
        if not shape(row, checklistKeys) or not workspaceId(row.planId) or seen[row.planId] then return false end
        local band = code(row.evidenceAgeBand, 16)
        if not band or not checklistBands[band] or not ns.Integer(row.itemId, 1) or not ns.Integer(row.units, 1, 2000)
            or not ns.Integer(row.expiresAt, raw.generatedAt + 1, raw.expiresAt)
            or not validChecklistPrice(row.maxUnitPrice, row.units) then return false end
        seen[row.planId] = true
        return true
    end, 20, 6 * 3600)
    if data and ns.Integer(data.schema, 1, 1) and data.scope.market == "opportunity-checklist" then return data end
end

local readOpportunityChecklist = scopedCache("opportunityChecklist", rawOpportunityChecklist, validateOpportunityChecklist)
rawOpportunityChecklist = nil
function ns.CachedOpportunityChecklist()
    local data, now = readOpportunityChecklist()
    if not data then return end
    local active, nextExpiry = {}, nil
    for _, row in ipairs(data.items) do
        if row.expiresAt > now then
            active[#active + 1] = row
            nextExpiry = math.min(nextExpiry or row.expiresAt, row.expiresAt)
        end
    end
    return active, nextExpiry
end

local alsoOnKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, characters = true, items = true }
local alsoOnItemKeys = { itemId = true, owners = true }
local alsoOnOwnerKeys = { characterIndex = true, observedAt = true, bags = true, bank = true, mail = true, auction = true }
local alsoOnLifetime = 86400
local alsoOnById = {}

local function validAlsoOnOwner(row, data, seen)
    if not shape(row, alsoOnOwnerKeys) then return end
    local index = ns.Integer(row.characterIndex, 1, #data.characters)
    if not index or seen[index] or not ns.Integer(row.observedAt, math.max(1, data.generatedAt - alsoOnLifetime), data.generatedAt)
        or not optionalInt(row, "bags", 1, 2147483647) or not optionalInt(row, "bank", 1, 2147483647)
        or not optionalInt(row, "mail", 1, 2147483647) or not optionalInt(row, "auction", 1, 2147483647)
        or not (row.bags or row.bank or row.mail or row.auction) then return end
    seen[index] = true
    return true
end

local function validateAlsoOn(data)
    if not shape(data, alsoOnKeys) or ns.Integer(data.schema, 1, 1) ~= 1
        or not validateConnectorHeader(data, alsoOnLifetime) or data.scope.market ~= "also-on" then return end
    if not array(data.characters, 8, function(name) return connectorText(name, 64) end) then return end
    local index = {}
    local items = array(data.items, 100, function(item)
        if not shape(item, alsoOnItemKeys) then return end
        local itemId = ns.Integer(item.itemId, 1)
        if not itemId or index[itemId] then return end
        local seen = {}
        local owners = array(item.owners, #data.characters, function(row) return validAlsoOnOwner(row, data, seen) end)
        if not owners or #owners == 0 then return end
        index[itemId] = owners
        return true
    end)
    if not items then return end
    alsoOnById = index
    return data
end

local readAlsoOn = scopedCache("alsoOn", rawAlsoOn, validateAlsoOn)
rawAlsoOn = nil
function ns.CachedHoldings()
    local data, now = readAlsoOn()
    if data then return data, now, alsoOnLifetime end
end

function ns.CachedAlsoOn(itemId)
    local data, now = readAlsoOn()
    if data and alsoOnById[itemId] then return alsoOnById[itemId], data.characters, now, alsoOnLifetime end
end

local targetsKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, restock = true, drops = true, wanted = true }
local restockKeys = { itemId = true, name = true, targetQuantity = true }
local dropKeys = { itemId = true, name = true, attempts = true, userEstimatedChance = true }

local function validDrop(row)
    if not shape(row, dropKeys) or not ns.Integer(row.itemId, 1, 2147483647)
        or not connectorText(row.name, 180) or not ns.Integer(row.attempts, 0, 2147483647)
        or ns.IsSecret(row.userEstimatedChance) then return false end
    if row.userEstimatedChance == nil then return true end
    local estimate = ns.Value(row.userEstimatedChance, "number")
    return estimate and estimate > 0 and estimate <= 1
end

local function validWanted(rows)
    if ns.IsSecret(rows) then return false end
    if rows == nil then return true end
    local seen = {}
    return array(rows, 500, function(value)
        local id = ns.Integer(value, 1)
        if not id or seen[id] then return false end
        seen[id] = true
        return true
    end)
end

local function validateTargets(raw)
    local data = shape(raw, targetsKeys)
    if not data or not ns.Integer(data.schema, 1, 1) or not validateConnectorHeader(data, 86400)
        or data.scope.market ~= "targets" then return end
    local seen = {}
    local function validRestock(row)
        if not shape(row, restockKeys) then return false end
        local id = ns.Integer(row.itemId, 1, 2147483647)
        if not id or seen[id] or not connectorText(row.name, 180)
            or not ns.Integer(row.targetQuantity, 1, 1000000) then return false end
        seen[id] = true
        return true
    end
    if array(data.restock, 100, validRestock) and array(data.drops, 300, validDrop) and validWanted(data.wanted) then return data end
end

local readTargets = scopedCache("targets", rawTargets, validateTargets)
rawTargets = nil
function ns.CachedTargets()
    local data = readTargets()
    if data then return data end
end

local goalsKeys = { schema = true, scope = true, generatedAt = true, expiresAt = true, characterId = true, goals = true }
local goalKeys = { name = true, measure = true, state = true, subject = true, observed = true, required = true,
    shortfall = true, isLowerBound = true, hasMissingObservations = true, deadline = true, owners = true, hints = true }
local goalsV2Keys = { schema = true, scope = true, generatedAt = true, expiresAt = true, characterId = true, goals = true, itemNeeds = true }
local goalV2Keys = { name = true, measure = true, state = true, subject = true, observed = true, required = true,
    shortfall = true, isLowerBound = true, hasMissingObservations = true, deadline = true, owners = true, hints = true, itemId = true }
local goalNeedKeys = { itemId = true, kind = true, name = true }
local goalOwnerKeys = { characterId = true, name = true }
local maxGoalNumber = 9007199254740991

local function validGoalOwners(owners)
    local seen = {}
    return array(owners, 20, function(owner)
        if not shape(owner, goalOwnerKeys) or not workspaceId(owner.characterId) or seen[owner.characterId]
            or not (owner.name == nil or connectorText(owner.name, 80)) then return false end
        seen[owner.characterId] = true
        return true
    end)
end

local function validGoalProgress(row)
    return optionalInt(row, "observed", 0, maxGoalNumber) and optionalInt(row, "required", 0, maxGoalNumber)
        and optionalInt(row, "shortfall", 0, maxGoalNumber)
        and (row.shortfall ~= nil) == (row.observed ~= nil and row.required ~= nil)
        and ns.Value(row.isLowerBound, "boolean") ~= nil and (not row.isLowerBound or row.observed ~= nil)
        and ns.Value(row.hasMissingObservations, "boolean") ~= nil
end

local function validGoal(row, schema)
    return shape(row, schema == 2 and goalV2Keys or goalKeys)
        and optionalInt(row, "itemId", 1, 2147483647) and (row.itemId == nil or ns.Value(row.measure, "string") == "ItemsHeld") and connectorText(row.name, 80)
        and ns.L.goalMeasures[ns.Value(row.measure, "string")] and ns.L.goalStates[ns.Value(row.state, "string")]
        and (row.subject == nil or connectorText(row.subject, 80)) and validGoalProgress(row)
        and optionalInt(row, "deadline", -62135596800, 253402300799) and validGoalOwners(row.owners)
        and array(row.hints, 5, function(hint) return connectorText(hint, 160) end)
end

local function validGoalNeed(row)
    return shape(row, goalNeedKeys) and ns.Integer(row.itemId, 1, 2147483647)
        and not ns.IsSecret(row.name) and not ns.IsSecret(row.kind)
        and (row.kind == "keep" and row.name == nil
            or row.kind == "production" and (row.name == nil or connectorText(row.name, 80)))
end

local function validateGoals(raw)
    local data = ns.Value(raw, "table")
    local schema = data and ns.Integer(data.schema, 1, 2)
    if schema and shape(data, schema == 2 and goalsV2Keys or goalsKeys) and validateConnectorHeader(data, 86400)
        and data.scope.market == "goals" and workspaceId(data.characterId)
        and array(data.goals, 200, function(row) return validGoal(row, schema) end)
        and not ns.IsSecret(data.itemNeeds) and (data.itemNeeds == nil or array(data.itemNeeds, 500, validGoalNeed)) then return data end
end

local readGoals = scopedCache("goals", rawGoals, validateGoals)
rawGoals = nil
function ns.CachedGoals()
    local data = readGoals()
    if data then return data end
end

local mailKeys = { destination = true, itemId = true, name = true, quantity = true, status = true }
local mailV2Keys = { destination = true, itemId = true, name = true, quantity = true, status = true,
    keepReason = true, keepNote = true, planName = true, neededByPlan = true, sentFromBags = true }
local mailStatuses = { ready = true, bound = true, ["binding-unknown"] = true }
local mailKeepReasons = { rule = true, reserve = true, restock = true }

local function validMailDetails(row, status)
    local keep = row.keepReason
    if ns.IsSecret(keep) or (keep ~= nil and not mailKeepReasons[ns.Value(keep, "string")])
        or (status == "reserve-held" and keep ~= "reserve") then return false end
    return not ns.IsSecret(row.keepNote) and (row.keepNote == nil or (keep == "reserve" and connectorText(row.keepNote, 111)))
        and optionalInt(row, "neededByPlan", 0, maxSafeInteger) and not ns.IsSecret(row.planName)
        and (row.planName == nil or (row.neededByPlan ~= nil and connectorText(row.planName, 64)))
        and optionalInt(row, "sentFromBags", 1, maxSafeInteger)
end

local function validateMail(raw)
    local data = shape(raw, connectorKeys)
    local schema = data and ns.Integer(data.schema, 1, 2)
    if not schema then return end
    local seen = {}
    local valid = validateConnector(data, function(row)
        if not shape(row, schema == 1 and mailKeys or mailV2Keys) then return false end
        local id = ns.Integer(row.itemId, 1, 2147483647)
        local status = ns.Value(row.status, "string")
        if not id or not status or not (mailStatuses[status] or (schema == 2 and status == "reserve-held"))
            or not ns.Integer(row.quantity, 1, maxSafeInteger) or not connectorText(row.destination, 120)
            or not connectorText(row.name, 180) or (schema == 2 and not validMailDetails(row, status)) then return false end
        local key = status .. ":" .. id
        if seen[key] then return false end
        seen[key] = true
        return true
    end, 300, 6 * 3600)
    if valid and valid.scope.market == "mail" then return valid end
end

local readMail = scopedCache("mail", rawMail, validateMail)
rawMail = nil
function ns.CachedMail()
    local data = readMail()
    if data then return data end
end

function ns.LiveBagCount(itemId)
    if not ns.Enabled("bags") then return end
    return ns.Integer(ns.Read(ns.Api(C_Item, "GetItemCount", GetItemCount), "number", itemId, false, false), 0, maxSafeInteger)
end
ns.SellBagCount = ns.LiveBagCount

function ns.ShoppingRemaining(item)
    if item.observedBagQuantity == nil or not ns.Enabled("bags") then return item.quantity, false end
    local count = ns.Integer(ns.Read(ns.Api(C_Item, "GetItemCount", GetItemCount), "number", item.itemId, false, false), 0, maxSafeInteger)
    if count == nil then return item.quantity, false end
    -- The exported shortfall already includes the last observed stock; count only net new bags.
    return math.max(0, item.quantity - math.max(0, count - item.observedBagQuantity)), true
end

local raidPrepAssignmentKeys = { templateName = true, source = true, raid = true, items = true, manualChecks = true }
local raidPrepRaidKeys = { name = true, plannedAt = true, cancelled = true }
local raidPrepItemKeys = { itemId = true, name = true, requiredQuantity = true, observedQuantity = true, holdings = true }
local raidPrepHoldingKeys = { location = true, quantity = true, knowledge = true, completeness = true, observedAt = true, source = true }
local raidPrepCheckKeys = { text = true, isChecked = true }

local function validPrepHolding(holding, location, generatedAt)
    if not shape(holding, raidPrepHoldingKeys) or code(holding.location, 16) ~= location
        or not optionalInt(holding, "quantity", 0, maxSafeInteger) or not optionalInt(holding, "observedAt", 1, generatedAt)
        or ns.IsSecret(holding.source) or (holding.source ~= nil and not connectorText(holding.source, 120)) then return false end
    if ns.IsSecret(holding.completeness) then return false end
    local completeness, knowledge = code(holding.completeness, 16), code(holding.knowledge, 16)
    if holding.completeness ~= nil and completeness ~= "complete" and completeness ~= "partial" and completeness ~= "unknown" then return false end
    if knowledge == "unknown" then
        return holding.quantity == nil and (holding.observedAt == nil or completeness == nil or completeness == "unknown")
    end
    if (knowledge ~= "known" and knowledge ~= "stale") or holding.observedAt == nil then return false end
    return (completeness == "complete" and holding.quantity ~= nil)
        or (completeness == "partial" and (holding.quantity == nil or holding.quantity > 0))
end

local function validPrepItem(item, generatedAt, seen)
    if not shape(item, raidPrepItemKeys) or not connectorText(item.name, 120)
        or not ns.Integer(item.requiredQuantity, 1, maxSafeInteger) or not optionalInt(item, "observedQuantity", 0, maxSafeInteger) then return false end
    local id = ns.Integer(item.itemId, 1)
    local holdings = array(item.holdings, 3, function(holding) return shape(holding, raidPrepHoldingKeys) end)
    if not id or seen[id] or not holdings or #holdings ~= 3 then return false end
    if not validPrepHolding(holdings[1], "bags", generatedAt) or not validPrepHolding(holdings[2], "bank", generatedAt)
        or not validPrepHolding(holdings[3], "mail", generatedAt) then return false end
    local total
    for _, holding in ipairs(holdings) do
        if holding.quantity ~= nil then total = (total or 0) + holding.quantity end
    end
    if item.observedQuantity ~= total then return false end
    seen[id] = true
    return true
end

local function validPrepCheck(check)
    return shape(check, raidPrepCheckKeys) and connectorText(check.text, 160) and ns.Value(check.isChecked, "boolean") ~= nil
end

local function validPrepAssignment(assignment, generatedAt)
    if not shape(assignment, raidPrepAssignmentKeys) or not connectorText(assignment.templateName, 80)
        or code(assignment.source, 32) ~= "raid-prep-assignment" or ns.IsSecret(assignment.raid) then return end
    local raid = assignment.raid
    if raid ~= nil and (not shape(raid, raidPrepRaidKeys) or not connectorText(raid.name, 180)
        or not ns.Integer(raid.plannedAt, 1, 253402300799) or ns.Value(raid.cancelled, "boolean") == nil) then return end
    local seen = {}
    if not array(assignment.items, 50, function(item) return validPrepItem(item, generatedAt, seen) end)
        or not array(assignment.manualChecks, 50, validPrepCheck) then return end
    local rows = #assignment.items + #assignment.manualChecks
    if rows > 0 then return 1 + rows end
end

local function validateRaidPrep(raw)
    local data = shape(raw, connectorKeys)
    if not data or ns.Integer(data.schema, 1, 1) ~= 1 then return end
    local rows = 0
    local valid = validateConnector(data, function(assignment)
        local count = validPrepAssignment(assignment, data.generatedAt)
        if not count then return false end
        rows = rows + count
        return rows <= 300
    end, 300, 6 * 3600)
    if valid and valid.scope.market == "raidprep" then return valid end
end

ns.CachedRaidPrep = scopedCache("raidPrep", rawRaidPrep, validateRaidPrep)
rawRaidPrep = nil

function ns.RaidPrepStock(itemId)
    if not ns.Enabled("bags") then return end
    local api = ns.Api(C_Item, "GetItemCount", GetItemCount)
    local bags = ns.Integer(ns.Read(api, "number", itemId, false, false), 0, maxSafeInteger)
    if bags == nil then return end
    if ns.Enabled("bank") then
        -- Same positional arguments as Shopping: includeBank and includeUses. A legacy client can ignore extra
        -- arguments without throwing; only claim bank coverage if toggling includeBank yields additional units.
        local includingBank = ns.Integer(ns.Read(api, "number", itemId, true, false), 0, maxSafeInteger)
        if includingBank and includingBank > bags then return includingBank, true end
    end
    return bags, false
end

function ns.RaidPrepRemaining(item)
    local stock, bank = ns.RaidPrepStock(item.itemId)
    if stock then return math.max(0, item.requiredQuantity - stock), bank end
end


function ns.GuideDone(planId, stepId)
    local guide = ns.db.guide
    return guide and guide.planId == planId and guide.completed[stepId] == true or false
end

function ns.ToggleGuideStep(stepId)
    local advice = ns.Advice()
    if not advice then return end
    for _, step in ipairs(advice.steps) do
        if step.id == stepId then
            local guide = ns.db.guide
            if not guide or guide.planId ~= advice.planId then
                guide = { planId = advice.planId, completed = {} }
                ns.db.guide = guide
            end
            local completed = {}
            for _, candidate in ipairs(advice.steps) do
                if candidate.id ~= stepId and guide.completed[candidate.id] then completed[candidate.id] = true end
            end
            completed[stepId] = not guide.completed[stepId] or nil
            guide.completed = completed
            ns.Touch()
            return
        end
    end
end
