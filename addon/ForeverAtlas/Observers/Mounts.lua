local _, ns = ...
local scanLimit = 512

local function capture()
    if not ns.capabilities.mounts or not ns.LiveCharacterKey() then return end
    local ids = ns.Read(ns.Api(C_MountJournal, "GetMountIDs"), "table")
    ns.NoteApiReply("mounts", ids ~= nil and #ids > 0)
    if not ids then return end
    local info = ns.Api(C_MountJournal, "GetMountInfoByID")
    local owned, seen = {}, {}
    for index = 1, math.min(#ids, scanLimit) do
        local id = ns.Integer(ids[index], 1)
        if id and not seen[id] then
            -- Require the journal ID echo (12) and explicit isCollected (11), not usability or spell ID.
            local ok, _, _, _, _, _, _, _, _, _, _, collected, echo = ns.Call(info, id)
            if ok and ns.Value(collected, "boolean") == true and ns.Integer(echo, 1) == id then
                seen[id] = true
                owned[#owned + 1] = id
            end
        end
    end
    if #owned > 0 then
        table.sort(owned)
        ns.SetSection("mounts", { completeness = "partial", ownedMountJournalIds = owned })
    end
end

ns.Capability("mounts", function()
    return ns.Api(C_MountJournal, "GetMountIDs") and ns.Api(C_MountJournal, "GetMountInfoByID")
end)
ns.Observe("mounts", capture, "PLAYER_ENTERING_WORLD", "NEW_MOUNT_ADDED")
