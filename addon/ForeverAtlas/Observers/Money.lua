local _, ns = ...

function ns.ReadMoney()
    return ns.Integer(ns.Read(GetMoney, "number"), 0, 9007199254740991)
end

function ns.CaptureMoney()
    local copper = ns.ReadMoney()
    if copper then ns.SetSection("money", { completeness = "complete", copper = copper }) end
    return copper
end

local function currencyAPIs()
    return ns.Api(C_CurrencyInfo, "GetCurrencyListSize", GetCurrencyListSize),
        ns.Api(C_CurrencyInfo, "GetCurrencyListInfo"), ns.Api(C_CurrencyInfo, "GetCurrencyListLink", GetCurrencyListLink)
end

function ns.ReadNamedCurrencies()
    local size, modern, link = currencyAPIs()
    local legacy = ns.Value(GetCurrencyListInfo, "function")
    if not (modern or (legacy and link)) then return end
    local count = ns.Integer(ns.Read(size, "number"), 0)
    if not count then return end
    local currencies, seen = {}, {}
    for i = 1, math.min(count, 200) do
        local id, quantity, name, maxQuantity
        if modern then
            local info = ns.Read(modern, "table", i)
            if info and ns.Value(info.isHeader, "boolean") == false then
                id = ns.Integer(info.currencyID, 1) or ns.LinkID(ns.Read(link, "string", i), "currency")
                quantity = ns.Integer(info.quantity, 0)
                name = ns.Plain(info.name, 200)
                maxQuantity = ns.Integer(info.maxQuantity, 1)
            end
        else
            local ok, label, header, _, _, _, amount = ns.Call(legacy, i)
            if ok and ns.Value(header, "boolean") == false then
                id = ns.LinkID(ns.Read(link, "string", i), "currency")
                quantity = ns.Integer(amount, 0)
                name = ns.Plain(label, 200)
            end
        end
        if id and quantity and not seen[id] then
            seen[id] = true
            currencies[#currencies + 1] = { currencyId = id, name = name, quantity = quantity, maxQuantity = maxQuantity }
        end
    end
    -- Only visible list rows are observed. Never expand headers to enumerate balances.
    return currencies
end

local function captureCurrencies()
    local currencies = ns.ReadNamedCurrencies()
    if currencies then ns.SetSection("currencies", { completeness = "partial", currencies = currencies }) end
end

ns.Capability("money", function() return type(GetMoney) == "function" end)
function ns.HasNamedCurrencies()
    local size, modern, link = currencyAPIs()
    return size and (modern or (link and type(GetCurrencyListInfo) == "function"))
end
ns.Capability("currencies", ns.HasNamedCurrencies)
ns.Observe("money", ns.CaptureMoney, "PLAYER_LOGIN", "PLAYER_ENTERING_WORLD", "PLAYER_MONEY", "PLAYER_REGEN_ENABLED")
ns.Observe("currencies", function() if ns.capabilities.currencies then captureCurrencies() end end,
    "PLAYER_ENTERING_WORLD", "CURRENCY_DISPLAY_UPDATE")
