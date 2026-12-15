local _, ns = ...
local category, version, maximumTabs, maximumSlots = "guildBank", 1, 8, 98
local open = false

local function available()
    return ns.Value(GetGuildInfo, "function") and ns.Value(GetCurrentGuildBankTab, "function")
        and ns.Value(GetGuildBankTabInfo, "function") and ns.Value(GetGuildBankItemInfo, "function")
        and ns.Value(GetGuildBankItemLink, "function")
end

-- An unreadable occupied slot is not empty. Keep the previous dated tab if any slot cannot be read.
local function readStacks(tab, slots)
    local stacks = {}
    for slot = 1, slots do
        local ok, texture, count = ns.Call(GetGuildBankItemInfo, tab, slot)
        local linked, link = ns.Call(GetGuildBankItemLink, tab, slot)
        if not ok or not linked or ns.IsSecret(texture) or ns.IsSecret(count) or ns.IsSecret(link) then return end
        if link ~= nil or texture ~= nil or (count ~= nil and count ~= 0) then
            local itemId, quantity = ns.LinkID(link, "item"), ns.Integer(count, 1)
            if not itemId or not quantity then return end
            stacks[#stacks + 1] = { slot = slot, itemId = itemId, quantity = quantity }
        end
    end
    return stacks
end

local function storeTab(guild, tab, name, at, stacks)
    local old = ns.character.sections[category]
    if old and (type(old) ~= "table" or old.version ~= version or type(old.tabs) ~= "table"
        or (ns.Integer(old.observedAt, 1) or 0) > at) then return end
    local tabs = { { tabIndex = tab, name = name, observedAt = at, stacks = stacks } }
    if old and old.guildName == guild then
        for _, previous in ipairs(old.tabs) do
            if previous.tabIndex ~= tab then tabs[#tabs + 1] = previous end
        end
    end
    table.sort(tabs, function(a, b) return a.tabIndex < b.tabIndex end)
    ns.SetSection(category, { version = version, completeness = "partial", guildName = guild, tabs = tabs }, category, at)
end

local function capture()
    if not open or not ns.character or not ns.Enabled(category) or not available() then return end
    local frame = ns.Value(GuildBankFrame, "table")
    if not frame or ns.Read(frame.IsVisible, "boolean", frame) ~= true then return end
    local tab = ns.Integer(ns.Read(GetCurrentGuildBankTab, "number"), 1, maximumTabs)
    local guild = ns.Plain(ns.Read(GetGuildInfo, "string", "player"), 128)
    local at = ns.Now()
    if not tab or not guild or not at then return end
    local ok, name, _, canView = ns.Call(GetGuildBankTabInfo, tab)
    name = ns.Plain(name, 128)
    if not ok or not name or ns.Value(canView, "boolean") ~= true then return end
    local slots = MAX_GUILDBANK_SLOTS_PER_TAB == nil and maximumSlots or ns.Integer(MAX_GUILDBANK_SLOTS_PER_TAB, 1, maximumSlots)
    if not slots then return end
    local stacks = readStacks(tab, slots)
    if stacks then storeTab(guild, tab, name, at, stacks) end
end

ns.Capability(category, available)
-- Opening the frame alone is not proof that slots have loaded. Observe the visible, selected tab on slot notifications;
-- never request a tab or walk the bank's other tabs, logs, money, or roster.
ns.ObserveEvent(category, "GUILDBANKFRAME_OPENED", function() open = true end)
ns.ObserveEvent(category, "GUILDBANKFRAME_CLOSED", function() open = false end)
ns.ObserveEvent(category, "PLAYER_ENTERING_WORLD", function() open = false end)
ns.Observe(category, capture, "GUILDBANKBAGSLOTS_CHANGED")
ns.GateScan(category, function() return open end, "GUILDBANKFRAME_CLOSED", "PLAYER_ENTERING_WORLD")
