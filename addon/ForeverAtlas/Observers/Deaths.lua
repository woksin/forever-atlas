local _, ns = ...
local category, maximum = "deaths", 128

ns.Capability(category, function()
    return ns.Read(ns.Api(C_EventUtils, "IsEventValid"), "boolean", "PLAYER_DEAD") == true
end)

ns.ObserveEvent("deaths", "PLAYER_DEAD", function()
    if not ns.character or not ns.Enabled(category) then return end
    local at = ns.Now()
    if not at then return end

    local old = ns.character.sections[category]
    local retained = {}
    if old then
        if type(old) ~= "table" or old.version ~= 1 or type(old.records) ~= "table" then return end
        if ns.Integer(old.observedAt, 1, 253402300799) and old.observedAt > at then return end
        for i = math.max(1, #old.records - maximum + 2), #old.records do
            retained[#retained + 1] = old.records[i]
        end
    end

    -- PLAYER_DEAD does not name the cause. Do not read combat events, recaps or other addons to fill it in.
    retained[#retained + 1] = {
        recordId = ns.RandomToken("death", at), at = at,
        level = ns.Integer(ns.Read(UnitLevel, "number", "player"), 1, 1000),
        zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 96) or ns.Plain(ns.Read(GetZoneText, "string"), 96),
    }
    ns.SetSection(category, { version = 1, completeness = "partial", records = retained })
end)
