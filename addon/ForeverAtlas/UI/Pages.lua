-- Which tab holds which page, and what the Now page says. No client APIs, so scripts/now-page.test.lua can run it.
local _, ns = ...

ns.tabs = { "now", "inventory", "goals", "session", "more" }
ns.morePages = { "today", "agenda", "shopping", "raidPrep", "sell", "characters", "professions", "timers",
    "guide", "settings", "hub", "route", "craftQueue" }

function ns.TabFor(page)
    for _, tab in ipairs(ns.tabs) do
        if tab == page then return tab end
    end
    return "more" -- Also pages opened from one of the More pages, such as storageData from Settings.
end

-- A line is its text plus a mark that changes when what it says changes, but not merely because time passed.
local function row(text, mark) return { text = text, mark = mark or text } end

local function unavailable(format, cache)
    local old = ns.CacheSummary(cache) == "expired"
    return row(string.format(format, old and ns.L.now.oldCache or ns.L.now.unknown))
end

local function upcoming(agenda, now, mail)
    local first, stale
    for _, item in ipairs(agenda.items) do
        if (item.kind == "mail-expiry") == mail and item.at > now then
            if ns.AgendaItemStale(item, now) then stale = true
            elseif not first or item.at < first.at then first = item end
        end
    end
    return first, stale
end

local function dueLine(agenda, now)
    local text = ns.L.now
    if not agenda then return unavailable(text.due, "agenda") end
    local item, stale = upcoming(agenda, now, false)
    if not item then return row(string.format(text.due, stale and text.unknown or text.nothing)) end
    return row(string.format(text.due, ns.AgendaItemLabel(item) .. " · " .. ns.AgendaTime(item.at)))
end

-- The current character's own inbox reading, for when the agenda has no upcoming mail.
local function observedMail(now)
    local character = ns.character
    local section = character and character.sections and character.sections.mail
    local first
    for _, mail in ipairs(section and section.mails or {}) do
        if mail.expiresAt and now and mail.expiresAt > now and (not first or mail.expiresAt < first) then first = mail.expiresAt end
    end
    if first then return first, section.observedAt end
end

local function mailLine(agenda, now)
    local text = ns.L.now
    local item, stale
    if agenda then item, stale = upcoming(agenda, now, true) end
    if item then return row(string.format(text.mail, ns.AgendaTime(item.at))) end
    local expires, observedAt = observedMail(now or ns.Now())
    if expires then
        local at = ns.AgendaTime(expires)
        return row(string.format(text.mail, string.format(text.mailSeen, at, ns.Age(observedAt))), "mail " .. at)
    end
    if not agenda then return unavailable(text.mail, "agenda") end
    return row(string.format(text.mail, stale and text.unknown or text.nothing))
end

local function goalLine()
    local text = ns.L.now
    local cache = ns.CachedGoals()
    if not cache then return unavailable(text.goal, "goals") end
    local open, unsure
    for _, goal in ipairs(cache.goals) do
        if ns.GoalApplies(goal.owners, cache.characterId) then
            if goal.state == "Open" then open = goal; break end
            if goal.state == "Unknown" then unsure = unsure or goal end
        end
    end
    local goal = open or unsure
    if not goal then return row(string.format(text.goal, text.nothing)) end
    local step = goal.hints[1] and (goal.name .. ": " .. goal.hints[1]) or goal.name
    return row(string.format(text.goal, step))
end

-- The route export tracks no progress, so only its first stop can be named.
local function routeLine()
    local route = ns.CachedRoute()
    if not route then return unavailable(ns.L.now.route, "route") end
    return row(string.format(ns.L.now.route, route.waypoints[1].label))
end

local function adviceLine()
    local text = ns.L.now
    local advice, reason = ns.TodayAdvice()
    if advice then
        local issued = advice.generatedAt or advice.issuedAt
        return row(string.format(text.advice, ns.Age(issued)), "advice " .. issued)
    end
    local _, _, expiredAt = ns.CachedRecommendations()
    if expiredAt then return row(string.format(text.oldAdvice, ns.Age(expiredAt)), "old " .. expiredAt) end
    return row(string.format(text.noAdvice, reason))
end

function ns.NowLines()
    local agenda, now = ns.CachedAgenda()
    return { dueLine(agenda, now), mailLine(agenda, now), goalLine(), routeLine(), adviceLine() }
end
