local _, ns = ...
local raw = ForeverAtlasRecommendations
ForeverAtlasRecommendations = nil
local checked, dataset, rejected, expiryScheduled = false, nil, nil, false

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

local function code(value)
    value = ns.Plain(value, 64)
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

local rootKeys = { schema = true, scope = true, issuedAt = true, expiresAt = true, importedAt = true,
    source = true, model = true, planId = true, actions = true, steps = true, items = true }
local scopeKeys = { accountToken = true, characterKey = true, market = true, gameBuild = true }
local function validate()
    local data = shape(raw, rootKeys)
    if not data or ns.Integer(data.schema, 1, 1) ~= 1 then return nil, "Unsupported advice schema" end
    if next(data) == "schema" and next(data, "schema") == nil then return nil, "No companion advice" end
    local scope = shape(data.scope, scopeKeys)
    if not scope or not text(scope, "accountToken", 128) or not text(scope, "characterKey", 128)
        or not text(scope, "gameBuild", 80) or not text(scope, "market", 96) then return nil, "Invalid advice scope" end
    local issued, expires = ns.Integer(data.issuedAt, 1, 253402300799), ns.Integer(data.expiresAt, 1, 253402300799)
    if not issued or not expires or expires <= issued or expires - issued > 30 * 86400
        or not optionalInt(data, "importedAt", 1, issued) then return nil, "Invalid advice timestamps" end
    if not text(data, "source", 96) or not text(data, "model", 48) or not code(data.planId)
        or not array(data.actions, 12, validAction) or not array(data.steps, 60, validStep) then return nil, "Invalid advice content" end
    local ids = {}
    for _, step in ipairs(data.steps) do
        if ids[step.id] then return nil, "Duplicate guide step" end
        ids[step.id] = true
    end
    local items = ns.Value(data.items, "table")
    if not items or getmetatable(items) ~= nil then return nil, "Invalid item cache" end
    local count = 0
    for itemId, row in pairs(items) do
        count = count + 1
        if count > 1000 or not ns.Integer(itemId, 1) or not validItem(row) then return nil, "Invalid item cache" end
    end
    return data
end

function ns.Advice()
    if not checked then
        checked = true
        if raw == nil then
            rejected = "No companion advice"
        else
            local ok, value, reason = pcall(validate)
            if ok then dataset, rejected = value, reason else rejected = "Invalid advice content" end
        end
        raw = nil
    end
    if not dataset then return nil, rejected end
    local scope, now = dataset.scope, ns.Now()
    if not ns.db or not ns.Enabled("identity") or scope.accountToken ~= ns.db.accountToken
        or scope.characterKey ~= ns.characterKey or scope.gameBuild == "Unknown" or scope.gameBuild ~= ns.db.gameBuild then
        return nil, "Advice belongs to another character, account or game build"
    end
    if not now or dataset.issuedAt > now then return nil, "Advice clock unavailable or not yet valid" end
    if dataset.expiresAt <= now then return nil, "Companion advice expired" end
    if not expiryScheduled then
        expiryScheduled = ns.Call(ns.Api(C_Timer, "After"), dataset.expiresAt - now + 1, function()
            if ns.RefreshUI then ns.RefreshUI() end
        end)
    end
    return dataset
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
