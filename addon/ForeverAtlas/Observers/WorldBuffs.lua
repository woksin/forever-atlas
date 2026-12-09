local _, ns = ...
local scanLimit = 40

-- Classic Era world buff spell ids. Whether Forever has these buffs or uses these ids is unverified; an id that is
-- never seen simply records nothing. The list is documented in docs/integrations/addon-savedvariables-v1.md.
local worldBuffs = {
    [16609] = true, [355366] = true, -- Warchief's Blessing
    [22888] = true, [355363] = true, -- Rallying Cry of the Dragonslayer
    [24425] = true, [355365] = true, -- Spirit of Zandalar
    [15366] = true, -- Songflower Serenade
    [22817] = true, [22818] = true, [22820] = true, -- Dire Maul tribute
    [23735] = true, [23736] = true, [23737] = true, [23738] = true, -- Sayge's Dark Fortune
    [23766] = true, [23767] = true, [23768] = true, [23769] = true,
}

function ns.IsWorldBuffSpell(spellId) return worldBuffs[spellId] == true end

local function aura(index)
    local read = ns.Api(C_UnitAuras, "GetBuffDataByIndex")
    if read then
        local data = ns.Read(read, "table", "player", index)
        if data then return true, data.spellId, data.expirationTime end
        return false
    end
    local ok, name, _, _, _, _, expires, _, _, _, spellId = ns.Call(UnitBuff, "player", index)
    return ok and (ns.IsSecret(name) or name ~= nil), spellId, expires
end

local function capture()
    local clock = ns.Read(GetTime, "number")
    if not ns.capabilities.worldBuffs or not clock or not ns.LiveCharacterKey() then return end
    local buffs, complete = {}, true
    for index = 1, scanLimit do
        local found, spellId, expires = aura(index)
        if not found then break end
        spellId, expires = ns.Integer(spellId, 1), ns.Value(expires, "number")
        if not spellId or not expires then
            -- A hidden or unreadable aura could be a world buff, so the list is no longer known to be whole.
            complete = false
        elseif worldBuffs[spellId] then
            local remaining = math.floor(expires - clock)
            if remaining >= 1 and remaining <= 604800 then
                buffs[#buffs + 1] = { spellId = spellId, remainingSeconds = remaining }
            else
                complete = false
            end
        end
    end
    table.sort(buffs, function(a, b) return a.spellId < b.spellId end)
    ns.SetSection("worldBuffs", { version = 1, completeness = complete and "complete" or "partial", buffs = buffs })
end

ns.Capability("worldBuffs", function()
    return type(GetTime) == "function" and (ns.Api(C_UnitAuras, "GetBuffDataByIndex") or type(UnitBuff) == "function")
end)
ns.Observe("worldBuffs", capture, "PLAYER_ENTERING_WORLD")
-- The queue cannot run after logout, so read at once. This runs before Export.lua seals the export.
ns.ObserveEvent("worldBuffs", "PLAYER_LOGOUT", function()
    if ns.Enabled("worldBuffs") then capture() end
end)
