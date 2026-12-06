local _, ns = ...
local category, tooltipName = "itemSetProgress", "ForeverAtlasItemSetScanTooltip"
local maxSets, maxMembers, maxBonuses = 16, 20, 12
local maxScans, maxLines = 64, 80
local tooltip

local function getTooltip()
    if not tooltip and ns.Value(UIParent, "table") then
        tooltip = ns.Read(CreateFrame, "table", "GameTooltip", tooltipName, UIParent, "GameTooltipTemplate")
        if tooltip and not ns.Call(tooltip.SetAlpha, tooltip, 0) then tooltip = nil end
    end
    return tooltip
end

local function trimmed(line) return line and line:match("^%s*(.-)%s*$") end

local function leftLine(index)
    local font = ns.Value(_G[tooltipName .. "TextLeft" .. index], "table")
    if font then return ns.Read(font.GetText, "string", font) end
end

-- Use the client's localized format strings, including the inactive bonus threshold.
local function bonusPattern(format)
    format = ns.Plain(format, 128)
    if not format then return end
    format = format:gsub("%%%d+%$", "%%")
    local parts, cursor = { "^%s*" }, 1
    for first, placeholder, after in format:gmatch("()%%([ds])()") do
        parts[#parts + 1] = format:sub(cursor, first - 1):gsub("(%W)", "%%%1")
        parts[#parts + 1] = placeholder == "d" and "%d+" or ".+"
        cursor = after
    end
    parts[#parts + 1] = format:sub(cursor):gsub("(%W)", "%%%1")
    parts[#parts + 1] = "%s*$"
    return table.concat(parts)
end

local function memberLines(first, total, itemName)
    local members, includesItem = {}, false
    for index = first, first + total - 1 do
        local member = ns.Plain(trimmed(leftLine(index)), 128)
        if not member then return end
        members[#members + 1] = { text = member }
        includesItem = includesItem or member == itemName
    end
    -- An unrelated tooltip line with a fraction is not sufficient proof of a set.
    if includesItem then return members end
end

local function bonusLines(first, last, active, inactive)
    local bonuses = {}
    for index = first, last do
        local line = ns.Plain(leftLine(index), 512)
        if line and ((active and line:match(active)) or (inactive and line:match(inactive))) then
            bonuses[#bonuses + 1] = { text = line }
            if #bonuses == maxBonuses then break end
        end
    end
    return bonuses
end

local function readSet(active, inactive, at)
    local itemName = ns.Plain(trimmed(leftLine(1)), 128)
    local lines = ns.Integer(ns.Read(tooltip.NumLines, "number", tooltip), 1, maxLines)
    if not itemName or not lines then return end
    for index = 2, lines do
        local line = ns.Plain(leftLine(index), 160)
        if line then
            local heading, equipped, total = line:match("^%s*(.-)%s+%((%d+)/(%d+)%)%s*$")
            local name = ns.Plain(heading, 128)
            total = ns.Integer(tonumber(total), 1, maxMembers)
            equipped = total and ns.Integer(tonumber(equipped), 0, total)
            if name and equipped and index + total <= lines then
                local members = memberLines(index + 1, total, itemName)
                if members then
                    return { name = name, equipped = equipped, total = total, observedAt = at, members = members, pieces = {},
                        bonuses = bonusLines(index + total + 1, lines, active, inactive) }, itemName
                end
            end
        end
    end
end

local function scan(itemId, setter, owner, slot, active, inactive, at)
    if not ns.Call(tooltip.SetOwner, tooltip, UIParent, "ANCHOR_NONE") then return end
    local set, itemName
    if ns.Call(tooltip.ClearLines, tooltip) and ns.Call(setter, tooltip, owner, slot) then
        local ok, _, link = ns.Call(tooltip.GetItem, tooltip)
        if ok and ns.LinkID(link, "item") == itemId then set, itemName = readSet(active, inactive, at) end
    end
    ns.Call(tooltip.Hide, tooltip)
    return set, itemName
end

local function capture()
    if not ns.character or ns.InCombat() or not getTooltip() then return end
    local at = ns.Now()
    if not at then return end
    local sections = ns.character.sections
    local itemInfo = ns.Api(C_Item, "GetItemInfoInstant", GetItemInfoInstant)
    local active, inactive = bonusPattern(ITEM_SET_BONUS), bonusPattern(ITEM_SET_BONUS_GRAY)
    local sets, byHeader, seen, scans = {}, {}, {}, 0
    local function visit(rawId, setter, owner, slot, equipped)
        local id = ns.Integer(rawId, 1)
        if not id or not slot or not setter or seen[id] or scans >= maxScans then return end
        seen[id] = true
        local ok, echo, _, _, equipType = ns.Call(itemInfo, id)
        equipType = ok and ns.Integer(echo, 1) == id and ns.Value(equipType, "string") or nil
        if not equipped and equipType == "" then return end
        scans = scans + 1
        local reading, name = scan(id, setter, owner, slot, active, inactive, at)
        if not reading then return end
        local key = reading.name .. "\t" .. reading.total
        local set = byHeader[key]
        if not set then
            if #sets == maxSets then return end
            byHeader[key], sets[#sets + 1], set = reading, reading, reading
        end
        if #set.pieces < maxMembers then
            set.pieces[#set.pieces + 1] = { itemId = id, name = name, equippedSlot = equipped and slot or nil,
                equipType = ns.Plain(equipType, 64) }
        end
    end

    if ns.Enabled("equipment") and sections.equipment then
        local setter = ns.Api(tooltip, "SetInventoryItem")
        for _, piece in ipairs(sections.equipment.slots or {}) do
            visit(piece.itemId, setter, "player", ns.Integer(piece.slot, 1, 19), true)
        end
    end
    if ns.Enabled("bags") and sections.bags then
        local setter = ns.Api(tooltip, "SetBagItem")
        for _, piece in ipairs(sections.bags.items or {}) do
            if scans == maxScans then break end
            local location = ns.Plain(piece.location, 32)
            if location then
                local bag, slot = location:match("^bag:(%d+):(%d+)$")
                bag = ns.Integer(tonumber(bag), 0, 12)
                if bag then visit(piece.itemId, setter, bag, ns.Integer(tonumber(slot), 1, 480), false) end
            end
        end
    end
    if #sets > 0 then ns.SetSection(category, { version = 1, completeness = "partial", sets = sets }, category, at) end
end

-- Runs after the existing equipment/bag observers. Only the private tooltip is touched.
ns.Observe(category, capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "PLAYER_EQUIPMENT_CHANGED",
    "BAG_UPDATE", "BAG_UPDATE_DELAYED", "PLAYER_REGEN_ENABLED")
