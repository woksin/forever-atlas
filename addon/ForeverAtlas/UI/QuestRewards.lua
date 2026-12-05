local _, ns = ...
local L, slots = ns.L.questRewards, ns.SellSlots
local call, read = slots.Call, slots.Read
local maxChoices = 16
local panel, open, visibleChoices

local function sellPrice(link, itemId)
    if not itemId then return end
    local cached = ns.Api(C_Item, "IsItemDataCachedByID")
    if cached and ns.Read(cached, "boolean", itemId) ~= true then return end
    local api = ns.Api(C_Item, "GetItemInfo", GetItemInfo)
    local ok, _, _, _, _, _, _, _, _, _, _, copper = ns.Call(api, link)
    if ok then return ns.Integer(copper, 0, 9007199254740991) end
end

local function choice(index, wanted)
    local link = ns.Read(GetQuestItemLink, "string", "choice", index)
    local id = ns.LinkID(link, "item")
    if id then visibleChoices[id] = true end
    local name = ns.Plain(ns.Read(GetQuestItemInfo, "string", "choice", index), 128) or L.unnamed
    local copper = sellPrice(link, id)
    local membership = id and wanted and (wanted[id] and L.wanted or L.notWanted) or L.wantedUnknown
    return string.format(L.row, index, name, copper and ns.Copper(copper) or L.priceUnknown, membership)
end

local function build(parent)
    local frame = ns.QolPanel(parent, parent, 0, 420, 64, L.title)
    if not frame then return end
    -- This is Atlas's own display; do not hook, move, or change the Blizzard reward buttons.
    frame.label = slots.Label(frame, "GameFontHighlightSmall", 8, -29, false)
    if frame.label then return frame end
end

function ns.RefreshQuestRewards()
    visibleChoices = nil
    local quest = open and ns.QolEnabled("questRewards") and ns.Value(QuestFrame, "table")
    local reward = quest and ns.Value(QuestFrameRewardPanel, "table")
    if not read(quest, "IsVisible", "boolean") or (reward and not read(reward, "IsVisible", "boolean")) then
        call(panel, "Hide"); return
    end
    local count = ns.Integer(ns.Read(GetNumQuestChoices, "number"), 0, maxChoices)
    if count == 0 then call(panel, "Hide"); return end
    panel = panel or build(quest)
    if not panel then return end
    local rows, cache = {}, ns.CachedTargets()
    local wanted = cache and cache.wanted and {}
    if wanted then for _, id in ipairs(cache.wanted) do wanted[id] = true end end
    visibleChoices = {}
    for index = 1, count or 0 do rows[index] = choice(index, wanted) end
    call(panel, "SetHeight", 38 + math.max(1, #rows) * 18)
    call(panel.label, "SetText", count and table.concat(rows, "\n") or L.unavailable)
    call(panel, "Show")
end

local function close()
    open = false
    ns.RefreshQuestRewards()
end

ns.On("QUEST_COMPLETE", function()
    open = true
    ns.RefreshQuestRewards()
    if ns.QolEnabled("questRewards") then ns.Call(ns.Api(C_Timer, "After"), 0, ns.RefreshQuestRewards) end
end)
ns.On("QUEST_FINISHED", close)
ns.On("QUEST_DETAIL", close)
ns.On("QUEST_PROGRESS", close)
ns.On("QUEST_GREETING", close)
ns.On("PLAYER_LEAVING_WORLD", close)
ns.On("ADDON_LOADED", function() if open then ns.RefreshQuestRewards() end end)
ns.On("GET_ITEM_INFO_RECEIVED", function(value, success)
    local id = ns.Integer(value, 1)
    if id and visibleChoices and visibleChoices[id] and ns.Value(success, "boolean") == true then ns.RefreshQuestRewards() end
end)
