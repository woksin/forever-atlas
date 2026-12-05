local _, ns = ...
local maximumRows, maximumCount = 32, 1000000
local pending, pendingAt = {}, nil

-- Never store the error object or a substring of it. Lua errors can embed names,
-- paths, API values or a traceback, even when they look like standard errors.
local function messageFor(problem)
    local text = ns.Value(problem, "string")
    if ns.IsSecret(problem) or (text and text:find("secret value", 1, true)) then
        return "Restricted client value"
    end
    return "Observer raised a Lua error"
end

local function buildText(value, pattern)
    local text = ns.Plain(value, 24)
    if text and text:match(pattern) then return text end
end

local function add(rows, row)
    for index, old in ipairs(rows) do
        if old.observer == row.observer then
            row.count = math.min(maximumCount, (ns.Integer(old.count, 1, maximumCount) or 0) + row.count)
            row.firstAt = math.min(ns.Integer(old.firstAt, 1) or row.firstAt, row.firstAt)
            row.lastAt = math.max(ns.Integer(old.lastAt, 1) or row.lastAt, row.lastAt)
            table.remove(rows, index)
            break
        end
    end
    if #rows >= maximumRows then table.remove(rows, 1) end
    rows[#rows + 1] = row
end

function ns.RecordObserverError(name, problem)
    if not ns.db or not ns.Enabled("observerErrors") then return end
    local at = ns.Now()
    if not at then return end
    local ok, _, build = ns.Call(GetBuildInfo)
    add(pending, { observer = name, message = messageFor(problem), count = 1, firstAt = at, lastAt = at,
        addonVersion = buildText(ns.db.addonVersion, "^%d[%d.]*%d$"), clientBuild = ok and buildText(build, "^%d+$") or nil })
    pendingAt = math.max(pendingAt or at, at)
end

function ns.FlushObserverErrors()
    -- Capture can fail before identity is known. Keep these rows only in memory
    -- until this session identifies its character; never guess a roster entry.
    if not ns.character or not pendingAt or not ns.Enabled("observerErrors") then return end
    local previous = ns.character.sections.observerErrors
    local rows = {}
    for index, entry in ipairs(previous and previous.rows or {}) do
        if index > maximumRows then break end
        rows[index] = entry
    end
    for _, row in ipairs(pending) do add(rows, row) end
    local at = math.max(pendingAt, previous and ns.Integer(previous.observedAt, 1) or 0)
    for _, row in ipairs(rows) do at = math.max(at, row.lastAt) end
    ns.SetSection("observerErrors", { version = 1, completeness = "partial", rows = rows }, nil, at)
    ns.ResetObserverErrors()
end

function ns.ResetObserverErrors()
    pending, pendingAt = {}, nil
end
