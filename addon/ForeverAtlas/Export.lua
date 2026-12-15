local _, ns = ...

-- ExportAudience: Private. SavedVariables are for the owner’s local import.
function ns.Export()
    ns.QueueCategory("clientBuild")
    ns.QueueCategory("realmClock")
    ns.QueueCategory("hearth")
    ns.QueueCategory("activeBuffs")
    ns.QueueCategory("pvpProgress")
    ns.QueueCategory("watchedQuests")
    ns.QueueCategory("repeatableQuests")
    -- An explicit export runs queued scans now unless combat-locked; then they complete before logout.
    ns.FlushScans(false)
    if not ns.SealExport(true) then
        ns.Report(ns.L.chat.noExport)
        return
    end
    ns.Report(ns.L.chat.writtenOnLogout)
    ns.Report(ns.L.chat.selectImport)
    ns.Report(ns.L.chat.privateExport)
    if ns.RefreshUI then ns.RefreshUI() end
end

function ns.Status()
    local count = 0
    for _ in pairs(ns.db.characters) do count = count + 1 end
    local text = ns.L.chat
    ns.Report(string.format(text.status, ns.db.schema, ns.db.exportGeneration, count))
    local now = ns.Now()
    for _, category in ipairs(ns.collectionOrder) do
        local name = category[1]
        local section = ns.character and ns.character.sections[name]
        local age = now and section and section.observedAt and math.max(0, now - section.observedAt)
        local state = ns.Enabled(name) and (section and section.completeness or "unknown") or "disabled"
        if name == "identity" and ns.character and ns.Enabled(name) then state = "observed" end
        ns.Report(string.format(text.statusRow, name, ns.L.completeness[state] or state,
            age and string.format(text.secondsOld, age) or text.ageUnknown))
    end
end

ns.On("PLAYER_LOGOUT", function()
    -- Logout cannot cause in-game stutter; run what is still queued so the last snapshots are kept.
    ns.FlushScans(true)
    if ns.SuspendSession then ns.SuspendSession() end
    ns.CaptureAddonCost()
    ns.SealExport(false)
end)
