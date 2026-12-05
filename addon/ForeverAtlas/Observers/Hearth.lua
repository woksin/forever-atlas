local _, ns = ...
local hearthstoneId = 6948

local function cooldownAPI()
    return ns.Api(C_Container, "GetItemCooldown", GetItemCooldown)
end

local function readCooldown()
    local count = ns.Integer(ns.Read(ns.Api(C_Item, "GetItemCount", GetItemCount), "number", hearthstoneId), 1)
    if not count then return end
    local ok, start, duration, enabled = ns.Call(cooldownAPI(), hearthstoneId)
    if not ok or ns.IsSecret(enabled) or (enabled ~= 1 and enabled ~= true) then return end
    start, duration = ns.Value(start, "number"), ns.Value(duration, "number")
    if not start or not duration or start < 0 or not (duration >= 0 and duration <= 86400) then return end
    if start == 0 and duration == 0 then return 0 end
    if start == 0 or duration == 0 then return end
    local now = ns.Read(GetTime, "number")
    if now and now >= start then
        return ns.Integer(math.ceil(math.max(0, duration - (now - start))), 0, 86400)
    end
end

local function capture()
    if not ns.LiveCharacterKey() then return end
    local location = ns.Plain(ns.Read(GetBindLocation, "string"), 128)
    local remaining = readCooldown()
    if location or remaining then
        ns.SetSection("hearth", { version = 1, completeness = "partial", bindLocation = location, remainingSeconds = remaining })
    end
end

ns.Capability("hearth", function() return ns.Value(GetBindLocation, "function") or cooldownAPI() end)
ns.Observe("hearth", capture, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "HEARTHSTONE_BOUND", "BAG_UPDATE_COOLDOWN", "BAG_UPDATE_DELAYED")
