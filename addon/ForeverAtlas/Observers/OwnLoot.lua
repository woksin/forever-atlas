local _, ns = ...
local category, capacity = "ownLoot", 128

local function matches(message, template, ...)
    template = ns.Value(template, "string")
    if not template then return false end
    local ok, expected = pcall(string.format, template, ...)
    return ok and message == expected
end

local function ownItem(message)
    local first, last = message:find("|c%x%x%x%x%x%x%x%x|Hitem:[^|]+|h%[[^|%c]+%]|h|r")
    if not first then first, last = message:find("|Hitem:[^|]+|h%[[^|%c]+%]|h") end
    if not first then return end
    local link = message:sub(first, last)
    local id = ns.LinkID(link, "item")
    if not id then return end
    -- Only a full match to the client's self-only templates counts. No names or raw chat are retained.
    if matches(message, LOOT_ITEM_SELF, link) then return id, 1 end
    for digits in (message:sub(1, first - 1) .. " " .. message:sub(last + 1)):gmatch("%d+") do
        local count = ns.Integer(tonumber(digits), 1)
        if count and matches(message, LOOT_ITEM_SELF_MULTIPLE, link, count) then return id, math.min(count, 1000000) end
    end
end

ns.On("CHAT_MSG_LOOT", function(value)
    local message = ns.Value(value, "string")
    if not message or #message > 2048 or (not ns.Enabled(category) and not ns.Enabled("instanceRecaps") and not ns.Enabled("disenchantYields") and not ns.Enabled("gatheringNodes")) or not ns.character or ns.LiveCharacterKey() ~= ns.characterKey then return end
    local id, count = ownItem(message)
    if id then
        ns.ObserveInstanceLoot(id, count)
        ns.ObserveDisenchantReceipt(id, count)
        ns.ObserveGatherReceipt(id, count)
    end
    if not ns.Enabled(category) then return end
    local now = ns.Now()
    if not id or not now then return end
    local rows, old = { { itemId = id, at = now } }, ns.character.sections[category]
    if type(old) == "table" and old.version == 1 then
        for _, row in ipairs(ns.Value(old.rows, "table") or {}) do
            if #rows >= capacity then break end
            if type(row) == "table" and ns.Integer(row.itemId, 1) and ns.Integer(row.at, 1, now) and
                (row.itemId ~= id or row.at ~= now) then rows[#rows + 1] = row end
        end
    end
    ns.SetSection(category, { version = 1, completeness = "partial", rows = rows }, nil, now)
end)
