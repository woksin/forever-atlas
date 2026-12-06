local _, ns = ...
local maxSeconds = 86400

-- Match complete client text, not substrings, item templates, or a guessed English phrase.
local function formatPattern(value, token, capture)
    value = ns.Plain(value, 512)
    local first, last
    if value then
        first, last = value:find(token, 1, true)
        if not first then first, last = value:find("%1$" .. token:sub(2), 1, true) end
    end
    if not first or value:find("%", last + 1, true) or value:sub(1, first - 1):find("%", 1, true) then return end
    local function escape(text) return (text:gsub("([^%w%s])", "%%%1")) end
    return "^" .. escape(value:sub(1, first - 1)) .. capture .. escape(value:sub(last + 1))
end

local units = {
    { 3600, "INT_SPELL_DURATION_HOURS", "HOURS_ABBR", "HOURS", "D_HOURS" },
    { 60, "INT_SPELL_DURATION_MIN", "MINUTES_ABBR", "MINUTES", "D_MINUTES" },
    { 1, "INT_SPELL_DURATION_SEC", "SECONDS_ABBR", "SECONDS", "D_SECONDS" },
}

local function durationPatterns()
    local patterns = {}
    for _, unit in ipairs(units) do
        for index = 2, #unit do
            local text = ns.Value(_G[unit[index]], "string")
            if text and #text <= 80 then
                for replacement = 1, 2 do
                    local variant = text:gsub("|4([^:;]+):([^:;]+);", function(singular, plural)
                        return replacement == 1 and singular or plural
                    end)
                    local pattern = formatPattern(variant, "%d", "(%d+)")
                    -- Capture the position after the complete unit, including its suffix.
                    if pattern then patterns[#patterns + 1] = { pattern .. "()", unit[1] } end
                    if variant == text then break end
                end
            end
        end
    end
    return patterns
end

local function remainingSeconds(text, patterns)
    local total, previous = 0, maxSeconds
    text = text:match("^%s*(.-)%s*$")
    for _ = 1, 3 do
        local nextPart, value, scale
        for _, unit in ipairs(patterns) do
            local amount, after = text:match(unit[1])
            if after and (not nextPart or after > nextPart) then nextPart, value, scale = after, amount, unit[2] end
        end
        if not nextPart or scale >= previous or #value > 5 then return end
        total = total + tonumber(value) * scale
        previous = scale
        text = text:sub(nextPart):gsub("^%s+", "")
        if text == "" then return ns.Integer(total, 1, maxSeconds) end
    end
end

local bindingLabels = {
    { "ITEM_BIND_ON_USE", "bindOnUse" }, { "ITEM_BIND_ON_EQUIP", "bindOnEquip" },
    { "ITEM_SOULBOUND", "soulbound" }, { "ITEM_ACCOUNTBOUND", "account" }, { "ITEM_BNETACCOUNTBOUND", "account" },
    { "ITEM_BIND_TO_ACCOUNT", "account" }, { "ITEM_BIND_TO_BNETACCOUNT", "account" },
}

function ns.BagBindingReader(readAt)
    -- Structured bag-slot tooltip data is read-only. Do not create or manipulate a tooltip frame on older clients.
    local tooltip = ns.Api(C_TooltipInfo, "GetBagItem")
    if not tooltip or ns.InCombat() then return end
    local labels = {}
    for index, pair in ipairs(bindingLabels) do
        local text = ns.Plain(_G[pair[1]], 512)
        if text then labels[text] = index end
    end
    local tradePattern = formatPattern(BIND_TRADE_TIME_REMAINING, "%s", "(.+)")
    local patterns = tradePattern and durationPatterns()
    return function(bag, slot, itemId)
        local data = ns.Read(tooltip, "table", bag, slot)
        local lines = data and ns.Value(data.lines, "table")
        if not lines or ns.IsSecret(data.id) or (data.id ~= nil and ns.Integer(data.id, 1) ~= itemId) then return end
        local binding, groupLoot, tradeWindow = 0, false, nil
        for index = 2, math.min(#lines, 24) do
            local row = ns.Value(lines[index], "table")
            local text = row and ns.Plain(row.leftText, 512)
            if text then
                binding = math.max(binding, labels[text] or 0)
                local duration = tradePattern and text:match(tradePattern .. "$")
                if duration then
                    groupLoot = true
                    local seconds = remainingSeconds(duration, patterns)
                    if seconds then tradeWindow = { remainingSeconds = seconds, readAt = readAt } end
                end
            end
        end
        return binding > 0 and bindingLabels[binding][2] or nil, groupLoot, tradeWindow
    end
end
