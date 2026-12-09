local _, ns = ...
local L = ns.L
local strings = L.dataBroker
local dueWindow, maxRows = 86400, 3
local object, wakeAt, timerFrame

local function after(delay, callback)
    if ns.Call(ns.Api(C_Timer, "After"), delay, callback) then return true end
    timerFrame = timerFrame or ns.Read(CreateFrame, "table", "Frame")
    if not timerFrame then return false end
    timerFrame:SetScript("OnUpdate", function(self, elapsed)
        delay = delay - elapsed
        if delay > 0 then return end
        self:SetScript("OnUpdate", nil)
        callback()
    end)
    return true
end

local function agendaSnapshot(cache, now, characters)
    local crossAlt = cache.schema == 2
    local count, rows, nextAt = 0, {}, cache.expiresAt
    for _, item in ipairs(cache.items) do
        if not ns.AgendaItemStale(item, now) and item.at > now then
            if crossAlt then rows[#rows + 1] = item end
            local entersWindow = item.at - dueWindow
            if entersWindow <= now then
                count = count + 1
                if not crossAlt and count <= maxRows then rows[count] = item end
                nextAt = math.min(nextAt, item.at)
            else
                nextAt = math.min(nextAt, entersWindow)
            end
        end
    end
    if crossAlt then table.sort(rows, function(a, b) return a.at < b.at end) end
    return { tab = "agenda", source = strings.agenda, text = string.format(strings.due, count),
        generated = cache.generatedAt, now = now, nextAt = nextAt, rows = rows, characters = crossAlt and characters or nil }
end

local function snapshot()
    local agenda, now, characters = ns.AgendaOverview()
    if agenda then return agendaSnapshot(agenda, now, characters) end

    local recommendations, observedNow, expiredRecommendations = ns.CachedRecommendations()
    if recommendations then
        return { tab = "today", source = strings.recommendations,
            text = string.format(strings.suggested, #recommendations.items), generated = recommendations.generatedAt,
            now = observedNow, nextAt = recommendations.expiresAt, rows = recommendations.items }
    end

    local status, generated = ns.CacheSummary("agenda")
    if status == "expired" and (not expiredRecommendations or generated >= expiredRecommendations) then
        return { tab = "hub", source = strings.agenda, generated = generated }
    end
    return { tab = "hub", source = strings.recommendations, generated = expiredRecommendations }
end

local function refresh()
    local state = snapshot()
    if not object then return state end
    local text = state.text or strings.unknown
    if object.text ~= text then object.text = text end
    if state.nextAt then
        -- Wake at expiry or a due-window boundary, with an occasional scope recheck while showing a count.
        local nextAt = math.min(state.nextAt, state.now + 60)
        if not wakeAt or nextAt < wakeAt then
            local previous = wakeAt
            wakeAt = nextAt
            if not after(nextAt - state.now, function()
                if wakeAt ~= nextAt then return end
                wakeAt = nil
                refresh()
            end) then wakeAt = previous end
        end
    end
    return state
end

function ns.AtlasBrokerTooltip(tip)
    local add = ns.Api(tip, "AddLine")
    if not add then return end
    local state = refresh()
    add(tip, L.title)
    if state.generated then
        local now = ns.Now()
        if now and now >= state.generated then
            add(tip, string.format(strings.age, state.source, ns.RelativeAge(now - state.generated)))
        end
    end
    if state.rows then
        if state.characters then
            add(tip, strings.crossAlt)
            if #state.rows == 0 then add(tip, strings.noDue) end
            for i = 1, math.min(5, #state.rows) do
                local item = state.rows[i]
                local character = state.characters[item.characterDigest]
                add(tip, string.format(strings.altRow, character and character.name or strings.workspace,
                    ns.AgendaItemLabel(item), ns.AgendaTime(item.at), ns.AgendaEvidenceAge(item.evidenceAt, state.now)), 1, 1, 1, true)
            end
        else
            add(tip, state.tab == "agenda" and strings.dueWindow or strings.cached)
            for i = 1, math.min(maxRows, #state.rows) do
                local item = state.rows[i]
                local line = state.tab == "agenda" and string.format(strings.agendaRow, item.label, ns.AgendaTime(item.at)) or item.title
                add(tip, line, 1, 1, 1, true)
            end
        end
    else
        add(tip, state.generated and strings.expired or strings.unavailable)
    end
    add(tip, strings.open)
end

local function register()
    if object then return end
    local getLibrary = ns.Api(LibStub, "GetLibrary")
    local broker = ns.Read(getLibrary, "table", LibStub, "LibDataBroker-1.1", true)
    if not broker then return end
    object = ns.Read(ns.Api(broker, "NewDataObject"), "table", broker, "Forever Atlas", {
        type = "data source", label = L.title, icon = "Interface\\Icons\\INV_Misc_Book_09", text = strings.unknown,
        OnTooltipShow = ns.AtlasBrokerTooltip,
        OnClick = function() ns.Open(refresh().tab) end,
    })
    if object then refresh() end
end

local function refreshAfterLogin()
    register()
    -- Identity and game build can be captured by the observer queue after the login event.
    if not object then return end
    if ns.Call(ns.Api(C_Timer, "After"), 1, refresh) then return end
    refresh()
end

ns.On("ADDON_LOADED", register)
ns.On("PLAYER_LOGIN", refreshAfterLogin)
ns.On("PLAYER_ENTERING_WORLD", refreshAfterLogin)
