local _, ns = ...

local function capture()
    local now = ns.Now()
    local count = ns.Integer(ns.Read(GetNumSavedInstances, "number"), 0)
    if not ns.capabilities.lockouts or not count or not now then return end
    local instances, complete = {}, count <= 100
    for index = 1, math.min(count, 100) do
        local ok, name, _, reset, difficulty, locked, extended, _, raid, _, difficultyName = ns.Call(GetSavedInstanceInfo, index)
        name, locked = ns.Plain(name, 96), ns.Value(locked, "boolean")
        if ok and name and locked ~= nil then
            local seconds = ns.Integer(reset, 1)
            instances[#instances + 1] = { name = name, difficultyId = ns.Integer(difficulty, 0),
                difficulty = ns.Plain(difficultyName, 64), locked = locked, extended = ns.Value(extended, "boolean"),
                raid = ns.Value(raid, "boolean"), resetsAt = seconds and now + seconds }
        else
            complete = false
        end
    end
    ns.SetSection("lockouts", { completeness = complete and "complete" or "partial", instances = instances })
end

ns.Capability("lockouts", function() return type(GetNumSavedInstances) == "function" and type(GetSavedInstanceInfo) == "function" end)
-- Wait for the client's list refresh; merely logging in does not prove that an empty list is authoritative.
ns.Observe("lockouts", capture, "UPDATE_INSTANCE_INFO")
