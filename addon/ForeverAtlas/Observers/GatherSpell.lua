local _, ns = ...
local spellNames

-- Only gather families reported by the client. Never use the contents of a slot to guess its source.
local gatherSpells = {
    herb = { 2366, 2368, 3570, 11993, 28695, 50300, 74519 },
    ore = { 2575, 2576, 3564, 10248, 29354, 32606, 50310, 74517 },
    skinning = { 8613, 8617, 8618, 10768, 32678, 50305, 74522 },
}

function ns.GatherSpellKind(spellId, name)
    if spellId then
        for kind, ids in pairs(gatherSpells) do
            for _, id in ipairs(ids) do if spellId == id then return kind, true end end
        end
    end
    if not spellNames then
        local api = ns.Api(C_Spell, "GetSpellName", GetSpellInfo)
        spellNames = {}
        for kind, ids in pairs(gatherSpells) do
            for _, id in ipairs(ids) do
                local familyName = ns.Plain(ns.Read(api, "string", id), 128)
                if familyName then spellNames[familyName] = kind end
            end
        end
    end
    return name and spellNames[name], next(spellNames) ~= nil
end
