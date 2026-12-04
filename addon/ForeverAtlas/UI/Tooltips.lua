local _, ns = ...
local hooked = false
local legacy = setmetatable({}, { __mode = "k" })

local function allowed(module)
    return ns.db.settings.tooltips[module] ~= false and not ns.TooltipDeferral(module)
end

local function appendStock(lines, item)
    local owners = ns.SortedCharacters(item.owners)
    if #owners == 0 then return end
    local total = 0
    for _, owner in pairs(item.owners) do total = total + owner.quantity end
    lines[#lines + 1] = "Observed total: " .. total .. " (snapshots, may be incomplete)"
    for i = 1, math.min(6, #owners) do
        local key, owner = owners[i], item.owners[owners[i]]
        lines[#lines + 1] = ns.CharacterLabel(key) .. ": " .. owner.quantity .. " (" .. ns.ShortLocations(owner) .. ")"
    end
    if #owners > 6 then lines[#lines + 1] = "More locations in Inventory search" end
end

local function appendCrafters(lines, item)
    local names, keys = {}, ns.SortedCharacters(item.crafters)
    for i = 1, math.min(#keys, 6) do names[#names + 1] = ns.CharacterLabel(keys[i]) end
    if #names > 0 then lines[#lines + 1] = "Observed crafters: " .. table.concat(names, ", ") .. (#keys > 6 and " …" or "") end
end

local function appendAdvice(lines, advice, itemId)
    local row = advice and advice.items[itemId]
    if not row then return end
    local before = #lines
    if row.vendorCopper and allowed("vendor") then lines[#lines + 1] = "Vendor (cached): " .. ns.Copper(row.vendorCopper) end
    if row.marketNetCopper and allowed("market") then lines[#lines + 1] = "Market net (estimate): " .. ns.Copper(row.marketNetCopper) end
    if row.disenchantCopper and allowed("de") then lines[#lines + 1] = "Disenchant (estimate): " .. ns.Copper(row.disenchantCopper) end
    if allowed("transfer") then
        if row.transfer then lines[#lines + 1] = "Transfer: " .. row.transfer end
        if row.reservation then lines[#lines + 1] = "Reserved: " .. row.reservation end
    end
    if row.upgrade and allowed("upgrade") then
        lines[#lines + 1] = "Upgrade hint (" .. row.upgradeConfidence .. " confidence): " .. row.upgrade
    end
    if #lines > before then
        lines[#lines + 1] = "Cache · " .. advice.scope.market .. " · " .. advice.source .. " · " .. ns.Age(advice.issuedAt)
    end
end

local function annotate(tooltip, itemId)
    if not ns.db or not itemId or ns.InCombat() or not ns.Enabled("identity") then return end
    if tooltip ~= GameTooltip and tooltip ~= ItemRefTooltip then return end
    local lines = {}
    if allowed("stock") or allowed("crafters") then
        local item = ns.Inventory()[itemId]
        if item then
            if allowed("stock") then appendStock(lines, item) end
            if allowed("crafters") then appendCrafters(lines, item) end
        end
    end
    appendAdvice(lines, ns.Advice(), itemId)
    if #lines == 0 then return end
    ns.Call(tooltip.AddLine, tooltip, "Forever Atlas", 0.89, 0.72, 0.43)
    for _, line in ipairs(lines) do ns.Call(tooltip.AddLine, tooltip, line, 0.84, 0.89, 0.94, true) end
end

local function hookLegacy(tooltip)
    if not tooltip or legacy[tooltip] then return end
    local function onItem(frame)
        if ns.InCombat() then return end
        local ok, _, link = ns.Call(frame.GetItem, frame)
        if ok then annotate(frame, ns.LinkID(link, "item")) end
    end
    legacy[tooltip] = ns.Call(tooltip.HookScript, tooltip, "OnTooltipSetItem", onItem) or nil
end

function ns.CheckTooltip()
    if hooked then return end
    local enums = ns.Value(Enum, "table")
    local types = enums and ns.Value(enums.TooltipDataType, "table")
    local itemType = types and ns.Integer(types.Item, 0)
    if itemType and not next(legacy) then
        hooked = ns.Call(ns.Api(TooltipDataProcessor, "AddTooltipPostCall"), itemType, function(tooltip, data)
            data = ns.Value(data, "table")
            if data then annotate(tooltip, ns.Integer(data.id, 1)) end
        end)
    end
    if not hooked then
        hookLegacy(GameTooltip)
        hookLegacy(ItemRefTooltip)
    end
end

function ns.TooltipAvailable() return hooked or next(legacy) ~= nil end
