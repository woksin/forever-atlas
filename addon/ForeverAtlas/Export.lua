-- Unverified in a live Forever client
local _, ns = ...
local sections = { "bags", "bank", "equipment", "professions", "money" }

local function status()
    local count = 0
    for _ in pairs(ns.db.characters) do
        count = count + 1
    end
    ns.Report(string.format("schema %d, generation %d, characters %d.", ns.db.schema, ns.db.exportGeneration, count))
    local now = ns.Now()
    for _, name in ipairs(sections) do
        local section = ns.character and ns.character.sections[name]
        local age = now and section and section.observedAt and math.max(0, now - section.observedAt)
        local completeness = section and section.completeness or "unknown"
        ns.Report(string.format("%s: %s (%s)", name, completeness, age and string.format("%ds old", age) or "age unknown"))
    end
end

local function export()
    local now = ns.Now()
    if not now then
        ns.Report("Export time unavailable.")
        return
    end
    ns.Flush()
    ns.db.exportGeneration = ns.db.exportGeneration + 1
    ns.db.exportedAt = now
    ns.Report("data is written on logout or /reload")
end

-- Finalize pending observations, but never give untouched sections a new timestamp.
ns.On("PLAYER_LOGOUT", ns.Flush)

local commands = ns.Value(SlashCmdList, "table")
if commands then
    SLASH_FOREVERATLAS1 = "/fatlas"
    commands.FOREVERATLAS = function(message)
        if not ns.db then
            ns.Report("SavedVariables unavailable or unsupported.")
            return
        end
        local command = (ns.Value(message, "string") or ""):match("^%s*(%S*)")
        if command == "export" then
            export()
        elseif command == "status" or command == "" then
            status()
        else
            ns.Report("Use /fatlas status or /fatlas export.")
        end
    end
end
