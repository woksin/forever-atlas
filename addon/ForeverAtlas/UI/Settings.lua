local _, ns = ...
local confirmingReset = false

local function refresh()
    ns.Touch()
    ns.RefreshUI()
end

local function toggle(category)
    if ns.InCombat() then return end
    local disabled = ns.db.settings.disabled
    if disabled[category] then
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
    refresh()
end

local function setScale(amount)
    local config = ns.db.settings
    config.scale = math.max(0.65, math.min(1.25, (config.scale or 1) + amount))
    ns.ApplyScale()
    refresh()
end

local function qualityOfLife(view)
    local L, settings = ns.L, ns.db.settings
    view.Title(L.qolTitle)
    for _, entry in ipairs(L.qolOptions) do
        local key, name = entry[1], entry[2]
        local overlap = ns.QolDeferral(key)
        if overlap then
            view.Secondary(string.format(L.qolDeferred, name, overlap))
        else
            view.Action(string.format(settings[key] == true and L.qolDisable or L.qolEnable, name), function()
                if ns.InCombat() or ns.QolDeferral(key) then return end
                settings[key] = settings[key] ~= true or nil
                ns.RefreshMailSummary()
                ns.RefreshVendorJunk()
                ns.RefreshVendorRepair()
                refresh()
            end)
        end
    end
    if ns.QolEnabled("vendorRepair") then
        local limit = ns.RepairLimitGold()
        view.Text(string.format(L.qolRepairLimit, limit))
        local function change(delta)
            if ns.InCombat() then return end
            settings.vendorRepairLimitGold = math.max(0, math.min(100, ns.RepairLimitGold() + delta))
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
    view.Title("Local sync & privacy")
    view.Secondary("The client writes SavedVariables on logout or normal /reload. The addon never sends data or triggers a reload.")
    view.Action("Prepare export · /fatlas export", ns.Export)
    view.Action(ns.L.storage.title, ns.OpenStorageData)
    if ns.limitReached then view.Secondary("The storage limit was reached. Some new observations were not saved.") end
    if ns.captureFailed then view.Secondary("Some client events or observations failed. Raw API errors are not logged.") end
    view.Title("Window & launcher")
    view.Secondary(ns.L.launcherControls)
    view.Text(string.format("Preferred scale: %.0f%% (automatically fitted to the screen)", (settings.scale or 1) * 100))
    view.Action("Decrease scale", function() setScale(-0.1) end)
    view.Action("Increase scale", function() setScale(0.1) end)
    view.Action(settings.hideLauncher and "Show minimap launcher" or "Hide minimap launcher", function()
        settings.hideLauncher = not settings.hideLauncher or nil
        ns.UpdateLauncher()
        refresh()
    end)
    view.Action(settings.agendaLoginNotice == true and ns.L.agendaLoginDisable or ns.L.agendaLoginEnable, function()
        settings.agendaLoginNotice = settings.agendaLoginNotice ~= true or nil
        refresh()
    end)
    view.Action(settings.raidPrepLoginNotice == true and ns.L.raidPrepLoginDisable or ns.L.raidPrepLoginEnable, function()
        settings.raidPrepLoginNotice = settings.raidPrepLoginNotice ~= true or nil
        ns.Touch()
        ns.RefreshUI()
    end)
    view.Action(settings.requestPlayedOnLogin == true and ns.L.playedRequestDisable or ns.L.playedRequestEnable, function()
        settings.requestPlayedOnLogin = settings.requestPlayedOnLogin ~= true or nil
        refresh()
    end)
    view.Action(settings.vendorHelper == true and ns.L.vendorDisable or ns.L.vendorEnable, function()
        if ns.InCombat() then return end
        settings.vendorHelper = settings.vendorHelper ~= true or nil
        ns.RefreshVendor()
        refresh()
    end)
    view.Action(settings.auctionPostHelper == true and ns.L.auctionPostDisable or ns.L.auctionPostEnable, function()
        if ns.InCombat() then return end
        settings.auctionPostHelper = settings.auctionPostHelper ~= true or nil
        ns.RefreshAuctionPost()
        refresh()
    end)
    view.Action(settings.mailHelper == true and ns.L.mailDisable or ns.L.mailEnable, function()
        if ns.InCombat() then return end
        settings.mailHelper = settings.mailHelper ~= true or nil
        ns.RefreshMail()
        refresh()
    end)
    qualityOfLife(view)
    view.Title("Observation categories")
    view.Secondary("Turning a category off stops new observations; it does not remove earlier snapshots. Select categories to import in the companion.")
    for _, category in ipairs(ns.collectionOrder) do
        local key, title = category[1], category[2]
        local state = settings.disabled[key] and "Off" or (ns.Enabled(key) and "On" or "Suspended")
        view.Action("[" .. state .. "] " .. title, function() toggle(key) end)
    end
    view.Title("Tooltip modules")
    if not ns.TooltipAvailable() then view.Secondary("No supported item tooltip hook was found on this client.") end
    view.Secondary("Overlapping lines defer to known loaded addons; no third-party data is read.")
    for _, module in ipairs(ns.tooltipOrder) do
        local key = module[1]
        local addon = ns.TooltipDeferral(key)
        local state = settings.tooltips[key] == false and "Off" or (addon and "Deferred to " .. addon or "On")
        view.Action("[" .. state .. "] " .. module[2], function()
            if settings.tooltips[key] == false then settings.tooltips[key] = nil else settings.tooltips[key] = false end
            refresh()
        end)
    end
    view.Title("Diagnostics & data reset")
    view.Action(settings.diagnostics and "Hide capability diagnostics" or "Show capability diagnostics", function()
        settings.diagnostics = not settings.diagnostics or nil
        refresh()
    end)
    if settings.diagnostics then
        local keys = {}
        for key in pairs(ns.capabilities) do keys[#keys + 1] = key end
        table.sort(keys)
        for _, key in ipairs(keys) do view.Text(key .. ": " .. (ns.capabilities[key] and "API present" or "unavailable")) end
    end
    if confirmingReset then
        view.Secondary("This clears all Atlas observations and sessions here, and changes the import identity. It cannot delete copies already imported. Enabled collection may begin again immediately.")
        view.Action("Confirm reset of all local Atlas observations", function()
            if ns.InCombat() then return end
            confirmingReset = false
            ns.Reset()
        end)
        view.Action("Cancel reset", function() confirmingReset = false; ns.RefreshUI() end)
    else
        view.Action("Reset all local observations…", function() confirmingReset = true; ns.RefreshUI() end)
    end
end
