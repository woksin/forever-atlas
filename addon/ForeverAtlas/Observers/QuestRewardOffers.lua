local _, ns = ...
local section, capacity, choiceLimit, maxCopper = "questRewardOffers", 24, 16, 9007199254740991
local active

local function available()
    return ns.character and ns.Enabled(section) and ns.Read(InCombatLockdown, "boolean") == false
        and ns.LiveCharacterKey() == ns.characterKey
end

local function visible()
    local frame = ns.Value(QuestFrame, "table")
    local reward = ns.Value(QuestFrameRewardPanel, "table")
    return frame and ns.Read(frame.IsVisible, "boolean", frame) == true
        and (not reward or ns.Read(reward.IsVisible, "boolean", reward) == true)
end

local function priceAndBinding(id, link)
    local cached = ns.Api(C_Item, "IsItemDataCachedByID")
    if cached and ns.Read(cached, "boolean", id) ~= true then return end
    local api = ns.Api(C_Item, "GetItemInfo", GetItemInfo)
    local ok, _, _, _, _, _, _, _, _, _, _, copper, _, _, bind = ns.Call(api, link)
    if ok then return ns.Integer(copper, 0, maxCopper), ns.Integer(bind, 0, 10) end
end

local function choice(index, prior)
    local link = ns.Read(GetQuestItemLink, "string", "choice", index)
    local itemId = ns.LinkID(link, "item")
    local ok, _, _, quantity, _, _, directId = ns.Call(GetQuestItemInfo, "choice", index)
    quantity = ok and ns.Integer(quantity, 1, 1000000) or nil
    directId = ok and ns.Integer(directId, 1) or nil
    if directId and itemId and directId ~= itemId then return end
    itemId = itemId or directId
    if prior and (prior.itemId and itemId and prior.itemId ~= itemId or prior.quantity and quantity and prior.quantity ~= quantity) then return end
    local copper, binding
    if itemId then copper, binding = priceAndBinding(itemId, link or itemId) end
    return { index = index, itemId = itemId or (prior and prior.itemId), quantity = quantity or (prior and prior.quantity),
        vendorUnitCopper = copper or (prior and prior.vendorUnitCopper), bindType = binding or (prior and prior.bindType) }
end

local function capture(offer, changedItem)
    if active ~= offer or not available() or not visible() then return end
    if offer.character and offer.character ~= ns.characterKey then return end
    local now = ns.Now()
    local questId = ns.Integer(ns.Read(GetQuestID, "number"), 1)
    local title = ns.Plain(ns.Read(GetTitleText, "string"), 256)
    local count = ns.Integer(ns.Read(GetNumQuestChoices, "number"), 1, choiceLimit)
    if not now or not questId or not title or not count then return end
    if offer.row and (offer.row.questId ~= questId or offer.row.questTitle ~= title or #offer.row.choices ~= count
        or ns.character.sections[section] ~= offer.stored or now < offer.row.at) then return end
    local choices, relevant, changed = {}, not changedItem, not offer.row
    for index = 1, count do
        local prior = offer.row and offer.row.choices[index]
        local row = choice(index, prior)
        if not row then return end
        choices[index] = row
        if row.itemId == changedItem and changedItem then relevant = true end
        if prior and (row.itemId ~= prior.itemId or row.quantity ~= prior.quantity or row.vendorUnitCopper ~= prior.vendorUnitCopper
            or row.bindType ~= prior.bindType) then changed = true end
    end
    if not relevant or not changed then return end
    local old = ns.character.sections[section]
    if old and (type(old) ~= "table" or old.version ~= 1) then return end
    local row = { id = offer.row and offer.row.id or ns.RandomToken("reward", now), questId = questId, questTitle = title,
        at = offer.row and offer.row.at or now, choices = choices }
    local rows = { row }
    for _, prior in ipairs(old and ns.Value(old.rows, "table") or {}) do
        if #rows >= capacity then break end
        if type(prior) == "table" and prior.id ~= row.id then rows[#rows + 1] = prior end
    end
    ns.SetSection(section, { version = 1, completeness = "partial", rows = rows }, nil, now)
    if ns.character.sections[section] ~= old then
        offer.row, offer.stored, offer.character = row, ns.character.sections[section], ns.characterKey
    end
end

local function opened()
    local offer = { deferred = ns.Read(InCombatLockdown, "boolean") ~= false }
    active = offer
    if offer.deferred or not available() then return end
    capture(offer)
    ns.Call(ns.Api(C_Timer, "After"), 0, function() ns.RunObserver(section, capture, offer) end)
end

local function closed() active = nil end
ns.ObserveEvent(section, "QUEST_COMPLETE", opened)
ns.ObserveEvent(section, "QUEST_FINISHED", closed)
ns.ObserveEvent(section, "QUEST_DETAIL", closed)
ns.ObserveEvent(section, "QUEST_PROGRESS", closed)
ns.ObserveEvent(section, "QUEST_GREETING", closed)
ns.ObserveEvent(section, "PLAYER_LEAVING_WORLD", closed)
ns.ObserveEvent(section, "PLAYER_REGEN_ENABLED", function()
    if active and active.deferred then
        active.deferred = false
        capture(active)
    end
end)
ns.ObserveEvent(section, "GET_ITEM_INFO_RECEIVED", function(value, success)
    if not active or not active.row or not available() or ns.Value(success, "boolean") ~= true then return end
    local id = ns.Integer(value, 1)
    if not id then return end
    for _, row in ipairs(active.row.choices) do
        if not row.itemId or (row.itemId == id and (row.vendorUnitCopper == nil or row.bindType == nil)) then
            capture(active, id)
            return
        end
    end
end)
