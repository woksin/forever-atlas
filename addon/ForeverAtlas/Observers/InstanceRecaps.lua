local _, ns = ...
local section, capacity = "instanceRecaps", 32
local active, character

local function save(row, now)
    local old = ns.character.sections[section]
    if old and old.version ~= 1 then return end
    local rows = { row }
    for _, prior in ipairs(old and old.rows or {}) do
        if #rows == capacity then break end
        if prior.id ~= row.id then rows[#rows + 1] = prior end
    end
    ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, now)
end

function ns.BeginInstanceRecap(id, name, now)
    if not ns.Enabled(section) then return end
    character = ns.characterKey
    save({ id = id, name = name, enteredAt = now }, now)
    active = { id = id, name = name, enteredAt = now, loot = {}, encounters = {} }
end

local function current()
    if not active or character ~= ns.characterKey or not ns.Enabled(section)
        or ns.LiveCharacterKey() ~= character then return end
    local stored = ns.character.sections[section]
    -- Clearing, pruning or evicting the pending entry must not resurrect it.
    if stored and stored.rows and stored.rows[1] and stored.rows[1].id == active.id then return active end
end

function ns.AbandonInstanceRecap()
    active = nil
end

function ns.EndInstanceRecap()
    local row, now = current(), ns.Now()
    active = nil
    if not row or not now or now < row.enteredAt then return end
    row.exitedAt = now
    save(row, now)
end

function ns.ObserveInstanceLoot(id, count)
    local row = current()
    if not row then return end
    for _, item in ipairs(row.loot) do
        if item.itemId == id then
            item.quantity = math.min(1000000, item.quantity + count)
            return
        end
    end
    if #row.loot < 32 then row.loot[#row.loot + 1] = { itemId = id, quantity = count } end
end

ns.ObserveEvent(section, "CHAT_MSG_MONEY", function(value)
    local row, message = current(), ns.Value(value, "string")
    local template = ns.Value(LOOT_MONEY_SELF, "string")
    if not row or not message or #message > 512 or not template or #template > 256 then return end
    local prefix, suffix = template:match("^([^%%]*)%%s([^%%]*)$")
    if not prefix or message:sub(1, #prefix) ~= prefix or (#suffix > 0 and message:sub(-#suffix) ~= suffix) then return end
    local amount = ns.Integer(ns.Read(GetMoneyFromString, "number", message:sub(#prefix + 1, #message - #suffix)), 1, 9007199254740991)
    if amount then row.goldCopper = math.min(9007199254740991, (row.goldCopper or 0) + amount) end
end)

local function encounter(phase, id, name)
    -- No combat log, no deferred read after a blocked encounter and no attempt inference.
    if not ns.Value(InCombatLockdown, "function") or ns.InCombat() then return end
    local row, now = current(), ns.Now()
    id, name = ns.Integer(id, 1), ns.Plain(name, 128)
    if row and now and now >= row.enteredAt and id and name and #row.encounters < 24 then
        row.encounters[#row.encounters + 1] = { encounterId = id, name = name, phase = phase, at = now }
    end
end

ns.ObserveEvent(section, "ENCOUNTER_START", function(...) encounter("start", ...) end)
ns.ObserveEvent(section, "ENCOUNTER_END", function(...) encounter("end", ...) end)
