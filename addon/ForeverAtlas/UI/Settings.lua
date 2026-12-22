local _, ns = ...
local confirmingReset = false

local function refresh()
    ns.Touch()
    ns.RefreshUI()
    if ns.RefreshOptions then ns.RefreshOptions() end
end

function ns.CollectionEnabled(category)
    return not ns.db.settings.disabled[category]
end

function ns.SetCollectionEnabled(category, enabled)
    if ns.InCombat() or enabled == ns.CollectionEnabled(category) then return end
    local disabled = ns.db.settings.disabled
    if category == "identity" or category == "xpGains" then ns.ResetExperienceObservation() end
    if category == "identity" or category == "activeBuffs" then ns.ResetActiveBuffBaseline() end
    if enabled then
        disabled[category] = nil
        ns.QueueCategory(category)
        if category == "identity" then
            for _, row in ipairs(ns.collectionOrder) do ns.QueueCategory(row[1]) end
        end
    else
        if category == "identity" or category == "bags" or category == "money" or category == "sessions" then ns.PauseSession() end
        disabled[category] = true
    end
    if category == "identity" or category == "bags" then
        ns.RefreshVendor()
        ns.RefreshAuctionPost()
        ns.RefreshMail()
        ns.RefreshVendorJunk()
    end
    return true
end

local function setScale(amount)
    ns.SetSetting("scale", math.max(0.65, math.min(1.25, (ns.Setting("scale") or 1) + amount)))
    ns.ApplyScale()
    refresh()
end

local function refreshQualityOfLife()
    ns.RefreshMailSummary()
    ns.RefreshVendorJunk()
    ns.RefreshVendorRepair()
    ns.RefreshQuestRewards()
end

local function toggleCharacterScope()
    if ns.InCombat() then return end
    ns.SetCharacterSettingsEnabled(not ns.CharacterSettingsEnabled())
    ns.ApplyScale()
    ns.UpdateLauncher()
    ns.RefreshVendor()
    ns.RefreshAuctionPost()
    ns.RefreshMail()
    refreshQualityOfLife()
    refresh()
end

local function qualityOfLife(view)
    local L = ns.L
    view.Title(L.qolTitle)
    for _, entry in ipairs(L.qolOptions) do
        local key, name = entry[1], entry[2]
        local overlap = ns.QolDeferral(key)
        if overlap then
            view.Secondary(string.format(L.qolDeferred, name, overlap))
        else
            view.Action(string.format(ns.Setting(key) == true and L.qolDisable or L.qolEnable, name), function()
                if ns.InCombat() or ns.QolDeferral(key) then return end
                ns.SetSetting(key, ns.Setting(key) ~= true)
                refreshQualityOfLife()
                refresh()
            end)
        end
    end
    if ns.QolEnabled("vendorRepair") then
        local limit = ns.RepairLimitGold()
        view.Text(string.format(L.qolRepairLimit, limit))
        local function change(delta)
            if ns.InCombat() then return end
            ns.SetSetting("vendorRepairLimitGold", math.max(0, math.min(100, ns.RepairLimitGold() + delta)))
            ns.RefreshVendorRepair()
            refresh()
        end
        if limit > 0 then view.Action(L.qolRepairDecrease, function() change(-1) end) end
        if limit < 100 then view.Action(L.qolRepairIncrease, function() change(1) end) end
    end
    local protected = ns.NeverSellItems()
    if #protected > 0 then
        view.Title(L.junkListTitle)
        for _, item in ipairs(protected) do
            view.Action(string.format(L.junkListRemove, item.name, item.id), function()
                if ns.InCombat() then return end
                ns.RemoveNeverSell(item.id)
                refresh()
            end)
        end
    end
end

function ns.Panels.settings(view)
    local settings = ns.db.settings
    local text = ns.L.settingsPanel
    view.Title(text.syncTitle)
    view.Secondary(text.syncNote)
    view.Action(text.prepare, ns.Export)
    local history = ns.L.playersMet
    view.Secondary(history.note)
    view.Action(settings.playersMet == true and history.disable or history.enable, function()
        ns.SetPlayersMet(settings.playersMet ~= true)
        refresh()
    end)
    view.Action(ns.L.storage.title, ns.OpenStorageData)
    if ns.limitReached then view.Secondary(text.limitReached) end
    if ns.captureFailed then view.Secondary(text.captureFailed) end
    view.Title(text.windowTitle)
    local characterOnly = ns.CharacterSettingsEnabled()
    view.Action((characterOnly and "[x] " or "[ ] ") .. text.characterOnly, toggleCharacterScope)
    view.Secondary(characterOnly and text.characterScope or text.accountScope)
    view.Secondary(text.scopeNote)
    view.Secondary(ns.L.launcherControls)
    view.Text(string.format(text.scale, (ns.Setting("scale") or 1) * 100))
    view.Action(text.decrease, function() setScale(-0.1) end)
    view.Action(text.increase, function() setScale(0.1) end)
    view.Action(ns.Setting("hideLauncher") and text.showLauncher or text.hideLauncher, function()
        ns.SetSetting("hideLauncher", not ns.Setting("hideLauncher"))
        ns.UpdateLauncher()
        refresh()
    end)
    view.Action(ns.Setting("agendaLoginPanel") == true and ns.L.loginAgenda.disable or ns.L.loginAgenda.enable, function()
        ns.SetSetting("agendaLoginPanel", ns.Setting("agendaLoginPanel") ~= true)
        refresh()
    end)
    view.Action(ns.Setting("raidPrepLoginNotice") == true and ns.L.raidPrepLoginDisable or ns.L.raidPrepLoginEnable, function()
        ns.SetSetting("raidPrepLoginNotice", ns.Setting("raidPrepLoginNotice") ~= true)
        refresh()
    end)
    view.Action(ns.Setting("requestPlayedOnLogin") == true and ns.L.playedRequestDisable or ns.L.playedRequestEnable, function()
        ns.SetSetting("requestPlayedOnLogin", ns.Setting("requestPlayedOnLogin") ~= true)
        refresh()
    end)
    view.Action(ns.Setting("hideDingSplit", nil, true) == true and ns.L.dingSplit.enable or ns.L.dingSplit.disable, function()
        ns.SetSetting("hideDingSplit", ns.Setting("hideDingSplit", nil, true) ~= true, nil, true)
        refresh()
    end)
    view.Action(ns.Setting("vendorHelper") == true and ns.L.vendorDisable or ns.L.vendorEnable, function()
        if ns.InCombat() then return end
        ns.SetSetting("vendorHelper", ns.Setting("vendorHelper") ~= true)
        ns.RefreshVendor()
        refresh()
    end)
    view.Action(ns.Setting("auctionPostHelper") == true and ns.L.auctionPostDisable or ns.L.auctionPostEnable, function()
        if ns.InCombat() then return end
        ns.SetSetting("auctionPostHelper", ns.Setting("auctionPostHelper") ~= true)
        ns.RefreshAuctionPost()
        refresh()
    end)
    view.Action(ns.Setting("mailHelper") == true and ns.L.mailDisable or ns.L.mailEnable, function()
        if ns.InCombat() then return end
        ns.SetSetting("mailHelper", ns.Setting("mailHelper") ~= true)
        ns.RefreshMail()
        refresh()
    end)
    ns.ShowSlashHelp(view.Title, view.Text)
    qualityOfLife(view)
    view.Title(text.categories)
    view.Secondary(text.categoriesNote)
    for _, category in ipairs(ns.collectionOrder) do
        local key, title = category[1], category[2]
        local state = not ns.CollectionEnabled(key) and text.off or (ns.Enabled(key) and text.on or text.suspended)
        view.Action(string.format(text.state, state, title), function()
            if ns.SetCollectionEnabled(key, not ns.CollectionEnabled(key)) then refresh() end
        end)
    end
    view.Title(text.tooltips)
    if not ns.TooltipAvailable() then view.Secondary(text.noHook) end
    view.Secondary(text.overlap)
    for _, module in ipairs(ns.tooltipOrder) do
        local key = module[1]
        local addon = ns.TooltipDeferral(key)
        local state = not ns.TooltipEnabled(key) and text.off or (addon and string.format(text.deferred, addon) or text.on)
        view.Action(string.format(text.state, state, module[2]), function()
            ns.SetSetting("tooltips", not ns.TooltipEnabled(key), key)
            refresh()
        end)
    end
    view.Title(text.diagnostics)
    view.Action(ns.Setting("diagnostics") and text.hideDiagnostics or text.showDiagnostics, function()
        ns.SetSetting("diagnostics", not ns.Setting("diagnostics"))
        refresh()
    end)
    if ns.Setting("diagnostics") then
        local keys = {}
        for key in pairs(ns.capabilities) do keys[#keys + 1] = key end
        table.sort(keys)
        for _, key in ipairs(keys) do view.Text(string.format(text.capability, key, ns.capabilities[key] and text.apiPresent or text.apiUnavailable)) end
    end
    if confirmingReset then
        view.Secondary(text.resetNote)
        view.Action(text.confirmReset, function()
            if ns.InCombat() then return end
            confirmingReset = false
            ns.Reset()
        end)
        view.Action(text.cancelReset, function() confirmingReset = false; ns.RefreshUI() end)
    else
        view.Action(text.reset, function() confirmingReset = true; ns.RefreshUI() end)
    end
end
