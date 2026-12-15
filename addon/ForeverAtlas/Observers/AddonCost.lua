local addonName, ns = ...

ns.Capability("addonCost", function() return ns.db ~= nil end)

local function metric(api)
    local value = ns.Read(api, "number", addonName)
    if value and value >= 0 and value <= 9007199254740991 then return value end
end

function ns.CaptureAddonCost()
    local now = ns.Now()
    if not now or not ns.character or not ns.Enabled("addonCost") then return end
    local reading = { version = 1, completeness = "partial", unverified = true,
        savedVariablesEstimatedBytes = ns.SavedVariablesEstimate() }
    if ns.Read(InCombatLockdown, "boolean") == false then
        reading.memoryKiB = metric(ns.Api(C_AddOns, "GetAddOnMemoryUsage", GetAddOnMemoryUsage))
        local profiling = ns.Read(ns.Api(C_CVar, "GetCVarBool", GetCVarBool), "boolean", "scriptProfile")
        if profiling == true then
            reading.cpuMilliseconds = metric(ns.Api(C_AddOns, "GetAddOnCPUUsage", GetAddOnCPUUsage))
        end
    end
    ns.SetSection("addonCost", reading, nil, now)
    -- If the storage budget refused the read, do not present it as saved.
    if ns.character.sections.addonCost == reading then return reading end
end

function ns.ReportAddonCost()
    local text = ns.L.addonCost
    local reading = ns.CaptureAddonCost()
    if not reading then
        ns.Report(text.notSaved)
        ns.ReportScanCounts()
        return
    end
    local function display(value, format) return value and string.format(format, value) or text.unknown end
    ns.Report(string.format(text.row, display(reading.memoryKiB, "%.2f KiB"),
        display(reading.cpuMilliseconds, "%.2f ms"), display(reading.savedVariablesEstimatedBytes, "%.0f B")))
    ns.Report(text.verdict)
    ns.ReportScanCounts()
end
