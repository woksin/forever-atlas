-- Unverified in a live Forever client
local _, ns = ...

local function capture()
    local copper = ns.Integer(ns.Read(GetMoney, "number"), 0)
    if copper ~= nil then
        ns.SetSection("money", { completeness = "complete", copper = copper })
    end
end

ns.Observe(capture, "PLAYER_LOGIN", "PLAYER_MONEY")
