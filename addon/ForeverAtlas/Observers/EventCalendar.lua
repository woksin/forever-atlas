local _, ns = ...
local category = "eventCalendar"
local limit = 64
local calendarKinds = { HOLIDAY = "holiday", SYSTEM = "world" }
local monthLengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 }

local function leap(year)
    return year % 4 == 0 and (year % 100 ~= 0 or year % 400 == 0)
end

-- The calendar's dates use its own clock. Compare them in that clock, using the current
-- client-calendar reading as the anchor for a reported end, not the computer's local zone.
local function calendarMinute(value)
    value = ns.Value(value, "table")
    if not value then return end
    local year, month = ns.Integer(value.year, 1970, 9999), ns.Integer(value.month, 1, 12)
    local hour, minute = ns.Integer(value.hour, 0, 23), ns.Integer(value.minute, 0, 59)
    if not year or not month or not hour or not minute then return end
    local daysInMonth = monthLengths[month] + (month == 2 and leap(year) and 1 or 0)
    local day = ns.Integer(value.monthDay, 1, daysInMonth)
    if not day then return end
    local prior = year - 1
    local days = prior * 365 + math.floor(prior / 4) - math.floor(prior / 100) + math.floor(prior / 400) + day - 1
    for index = 1, month - 1 do days = days + monthLengths[index] end
    if month > 2 and leap(year) then days = days + 1 end
    return (days * 24 + hour) * 60 + minute, day
end

local function activeEvent(info, minute, now)
    local kind = calendarKinds[ns.Value(info.calendarType, "string")]
    if not kind then return end
    local title = ns.Plain(info.title, 128)
    local start, finish = calendarMinute(info.startTime), calendarMinute(info.endTime)
    if not title or not start or not finish or start > minute or finish <= minute then return end
    local endsAt = ns.Integer(now - now % 60 + (finish - minute) * 60, now + 1, 253402300799)
    if endsAt then return { kind = kind, title = title, observedAt = now, reportedEndAt = endsAt } end
end

local function day(at) return math.floor(at / 86400) end

local function key(row)
    return day(row.observedAt) .. ":" .. row.kind .. ":" .. row.reportedEndAt .. ":" .. row.title
end

local function ordered(a, b)
    local first, second = day(a.observedAt), day(b.observedAt)
    if first ~= second then return first > second end
    if a.kind ~= b.kind then return a.kind < b.kind end
    if a.title ~= b.title then return a.title < b.title end
    return a.reportedEndAt < b.reportedEndAt
end

local function store(rows)
    if #rows == 0 then return end -- Empty is unknown; never overwrite earlier evidence.
    local old = ns.db[category]
    if old and old.version ~= 1 then return end
    local known = {}
    for _, row in ipairs(old and old.rows or {}) do known[key(row)] = row end
    local changed = false
    for _, row in ipairs(rows) do
        local id = key(row)
        if not known[id] or row.observedAt < known[id].observedAt then
            known[id], changed = row, true
        end
    end
    if not changed then return end
    local retained = {}
    for _, row in pairs(known) do retained[#retained + 1] = row end
    table.sort(retained, ordered)
    for index = limit + 1, #retained do retained[index] = nil end
    ns.db[category] = { version = 1, rows = retained }
    ns.Touch()
end

local function read(capture)
    local clock = ns.Api(C_DateAndTime, "GetCurrentCalendarTime")
    local count, event = ns.Api(C_Calendar, "GetNumDayEvents"), ns.Api(C_Calendar, "GetDayEvent")
    if not clock or not count or not event then return "absent" end
    local now = ns.Now()
    local minute, dayOfMonth = calendarMinute(ns.Read(clock, "table"))
    if not now or not minute then return "empty" end
    local size = ns.Integer(ns.Read(count, "number", 0, dayOfMonth), 1)
    if not size then return "empty" end
    local rows, answered = {}, false
    for index = 1, math.min(size, limit) do
        local info = ns.Read(event, "table", 0, dayOfMonth, index)
        if info and ns.Plain(info.calendarType, 32) then
            answered = true
            if capture then
                local row = activeEvent(info, minute, now)
                if row then rows[#rows + 1] = row end
            end
        end
    end
    store(rows)
    return answered and "answered" or "empty"
end

-- The diagnostics can sample availability even when calendar collection is off.
ns.ObserveAs(category, "identity", function()
    local capture = ns.Enabled(category)
    if capture or ns.Enabled("apiCapabilities") then
        ns.NoteApiCapability("calendar", read(capture))
    end
end, "PLAYER_LOGIN")
