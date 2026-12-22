local _, ns = ...
local text = ns.L.dingSplit
local pending, readings = {}, {}
local lastDing, combat

local function hidden()
    return ns.Setting("hideDingSplit", nil, true) == true
end

local function playerLevel()
    return ns.Integer(ns.Read(UnitLevel, "number", "player"), 1, 1000)
end

function ns.ObserveDingPlayedTime(seconds)
    local level, at = playerLevel(), ns.Read(GetTime, "number")
    if not level or not at or hidden() then return end
    local atDing = lastDing
    -- Let either event arrive first. If this reading straddled a ding while UnitLevel
    -- still named the old level, don't overwrite the previous stable reading for it.
    ns.Call(ns.Api(C_Timer, "After"), 0, function()
        if playerLevel() ~= level or (lastDing ~= atDing and lastDing.level ~= level) then return end
        if lastDing and level < lastDing.level then return end
        readings[level] = { seconds = seconds, at = at }
    end)
end

local function duration(seconds)
    if seconds >= 3600 then return string.format(text.hours, math.floor(seconds / 3600), math.floor(seconds / 60) % 60) end
    if seconds >= 60 then return string.format(text.minutes, math.floor(seconds / 60)) end
    return string.format(text.seconds, seconds)
end

local function flush()
    if hidden() then pending = {}; return end
    if combat or ns.InCombat() then return end
    for _, split in ipairs(pending) do
        local played = (split.estimated and "≈" or "") .. duration(split.seconds)
        local message = string.format(text.elapsed, split.reached, played)
        local best = ns.CachedBestLevelSplit(split.reached - 1)
        if best then
            local delta = split.seconds - best
            local sign = delta < 0 and "−" or (delta > 0 and "+" or "")
            message = string.format(text.comparison, message, sign, duration(math.abs(delta)))
        end
        ns.Report(message)
    end
    pending = {}
end

ns.On("PLAYER_LEVEL_UP", function(newLevel)
    local reached, at = ns.Integer(newLevel, 2, 1000), ns.Read(GetTime, "number")
    if not reached or (lastDing and reached <= lastDing.level) then return end
    local started = lastDing and lastDing.level == reached - 1 and lastDing.at
    local reading = readings[reached - 1]
    readings = { [reached] = readings[reached] }
    lastDing = { level = reached, at = at }
    -- We saw this level start, so its played time is known until a real reading replaces it.
    if at and not readings[reached] then readings[reached] = { seconds = 0, at = at } end
    if not at or not reading or reading.at > at or hidden() then return end
    -- If we saw this level start, reject a reading that predates it or could only
    -- describe the previous level (allow one second for the game's integer clock).
    if started and (reading.at < started or reading.seconds > reading.at - started + 1) then return end
    local elapsed = at - reading.at
    pending[#pending + 1] = { reached = reached, seconds = reading.seconds + math.floor(elapsed), estimated = elapsed > 0 }
    flush()
end)
ns.On("PLAYER_REGEN_DISABLED", function() combat = true end)
ns.On("PLAYER_REGEN_ENABLED", function() combat = false; flush() end)
