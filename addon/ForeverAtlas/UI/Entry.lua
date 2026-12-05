local _, ns = ...
local launcher

function ns.UpdateLauncher()
    if not ns.db or ns.InCombat() then return end
    if not launcher and Minimap and not ns.db.settings.hideLauncher then
        launcher = ns.Button(Minimap, 28, 22, "FA", function() ns.Open("today") end)
        launcher:SetFrameStrata("MEDIUM")
        launcher:SetPoint("BOTTOMLEFT", Minimap, "BOTTOMLEFT", 1, 0)
    end
    if launcher then launcher:SetShown(not ns.db.settings.hideLauncher) end
end

local function command(message)
    if not ns.db then ns.Report("SavedVariables unavailable or unsupported."); return end
    local word = (ns.Value(message, "string") or ""):match("^%s*(%S*)"):lower()
    if word == "" then ns.Open("today")
    elseif word == "status" then ns.Status()
    elseif word == "session" then ns.Open("session")
    elseif word == "export" then ns.Export()
    else ns.Report("Use /fatlas, /fatlas status, /fatlas session, or /fatlas export.") end
end

local function register()
    local commands = ns.Value(SlashCmdList, "table")
    if not commands then return end
    if commands.FOREVERATLAS or SLASH_FOREVERATLAS1 then
        ns.Report("Slash command already registered; use the Forever Atlas minimap launcher.")
        return
    end
    for name, alias in pairs(_G) do
        if type(name) == "string" and name:match("^SLASH_") and ns.Value(alias, "string") and alias:lower() == "/fatlas" then
            ns.Report("/fatlas already registered by another addon; use the Forever Atlas minimap launcher.")
            return
        end
    end
    SLASH_FOREVERATLAS1 = "/fatlas"
    commands.FOREVERATLAS = command
end

ns.On("PLAYER_LOGIN", register)
ns.On("PLAYER_LOGIN", ns.UpdateLauncher)
ns.On("PLAYER_REGEN_ENABLED", ns.UpdateLauncher)

local function reportAgendaAtLogin()
    if ns.db.settings.agendaLoginNotice ~= true then return end
    local agenda, now = ns.CachedAgenda()
    if not agenda then return end
    local count = 0
    for _, item in ipairs(agenda.items) do
        if item.at > now and item.at <= now + 86400 and item.status ~= "stale" then count = count + 1 end
    end
    ns.Report(string.format(ns.L.agendaLoginMessage, count))
end

local function reportRaidPrepAtLogin()
    if ns.db.settings.raidPrepLoginNotice ~= true then return end
    local prep, now = ns.CachedRaidPrep()
    if not prep then return end
    local count = 0
    for _, assignment in ipairs(prep.items) do
        local raid = assignment.raid
        if raid and not raid.cancelled and raid.plannedAt > now and raid.plannedAt <= now + 86400 then count = count + 1 end
    end
    if count > 0 then ns.Report(string.format(ns.L.raidPrepLoginMessage, count)) end
end

local function reportAtLogin()
    reportAgendaAtLogin()
    reportRaidPrepAtLogin()
end

local enteredWorld = false
ns.On("PLAYER_ENTERING_WORLD", function()
    if enteredWorld then return end
    enteredWorld = true
    if ns.db.settings.agendaLoginNotice ~= true and ns.db.settings.raidPrepLoginNotice ~= true then return end
    -- Identity capture is normally queued on the same event; wait for it before matching the cache.
    if not ns.Call(ns.Api(C_Timer, "After"), 1, reportAtLogin) then reportAtLogin() end
end)
