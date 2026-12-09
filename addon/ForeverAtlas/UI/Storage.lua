local _, ns = ...
local L = ns.L.storage
local counts, present, database, result
local popupKey = "FOREVER_ATLAS_CONFIRM_LOCAL_STORAGE_CLEANUP"

function ns.OpenStorageData()
    if not ns.db or ns.InCombat() then return end
    database, result = ns.db, nil
    counts, present = ns.StorageCounts()
    ns.Open("storageData")
end

local function accept(_, action)
    if type(action) ~= "table" or action.database ~= ns.db or not ns.Showing("storageData") or ns.InCombat() then return end
    local changed = ns.CleanStorage(action.name, action.days)
    counts, present = ns.StorageCounts()
    result = changed and L.changed or L.unchanged
    ns.RefreshUI()
end

local dialog = {
    text = "%s", button1 = L.confirm, button2 = L.cancel, OnAccept = accept,
    timeout = 0, whileDead = true, hideOnEscape = true,
}

local function canConfirm()
    if type(StaticPopupDialogs) ~= "table" or type(StaticPopup_Show) ~= "function" then return false end
    local existing = StaticPopupDialogs[popupKey]
    return existing == nil or existing == dialog
end

local function confirm(name, days)
    if not canConfirm() or not ns.db or database ~= ns.db or ns.InCombat() then return end
    StaticPopupDialogs[popupKey] = dialog
    local message = days and string.format(L.confirmPrune, days) or string.format(L.confirmClear, L.sections[name])
    ns.Call(StaticPopup_Show, popupKey, message, nil, { database = database, name = name, days = days })
end

local function drawSection(view, name, allowClear)
    local label = L.sections[name]
    local text = string.format(L.count, label, counts[name] or 0)
    if allowClear and present[name] then
        view.Action(text .. L.clearSuffix, function() confirm(name) end)
    else
        view.Text(text)
    end
end

function ns.Panels.storageData(view)
    view.Title(L.title)
    view.Action(L.back, function() ns.Open("settings") end)
    if database ~= ns.db or not counts then
        view.Secondary(L.reopen)
        return
    end
    view.Secondary(L.description)
    if result then view.Secondary(result) end
    local allowClear = canConfirm()
    if allowClear then
        for _, days in ipairs({ 7, 30, 90 }) do
            view.Action(string.format(L.prune, days), function() confirm(nil, days) end)
        end
    else
        view.Secondary(L.noConfirmation)
    end
    view.Title(L.byCharacter)
    drawSection(view, "identity")
    for _, name in ipairs(ns.StorageSections) do drawSection(view, name, allowClear) end
    view.Title(L.shared)
    drawSection(view, "activeSession")
    for _, name in ipairs(ns.StorageRootSections) do drawSection(view, name, allowClear) end
end
