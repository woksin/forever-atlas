local _, ns = ...

function ns.Export()
    ns.QueueCategory("clientBuild")
    ns.Flush()
    if not ns.SealExport(true) then
        ns.Report("No observed characters or export time unavailable.")
        return
    end
    ns.Report("data is written on logout or /reload")
    ns.Report("Select ForeverAtlas.lua in the companion's manual import. No data has been sent.")
    if ns.RefreshUI then ns.RefreshUI() end
end

function ns.Status()
    local count = 0
    for _ in pairs(ns.db.characters) do count = count + 1 end
    ns.Report(string.format("schema %d, generation %d, characters %d.", ns.db.schema, ns.db.exportGeneration, count))
    local now = ns.Now()
    for _, category in ipairs(ns.collectionOrder) do
        local name = category[1]
        local section = ns.character and ns.character.sections[name]
        local age = now and section and section.observedAt and math.max(0, now - section.observedAt)
        local state = ns.Enabled(name) and (section and section.completeness or "unknown") or "disabled"
        if name == "identity" and ns.character and ns.Enabled(name) then state = "observed" end
        ns.Report(string.format("%s: %s (%s)", name, state, age and string.format("%ds old", age) or "age unknown"))
    end
end

ns.On("PLAYER_LOGOUT", function()
    ns.Flush()
    if ns.SuspendSession then ns.SuspendSession() end
    ns.SealExport(false)
end)
