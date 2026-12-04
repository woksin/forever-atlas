local _, ns = ...
local open, ready = false, false

ns.On("MAIL_SHOW", function() open, ready = true, false end)
ns.On("MAIL_INBOX_UPDATE", function() if open then ready = true end end)
ns.On("MAIL_CLOSED", function() open, ready = false, false end)
ns.On("PLAYER_ENTERING_WORLD", function() open, ready = false, false end)

local function capture()
    if not open or not ready or not ns.capabilities.mail then return end
    local ok, visible, total = ns.Call(GetInboxNumItems)
    visible, total = ns.Integer(visible, 0), ns.Integer(total, 0)
    if not ok or not visible then return end
    local maxAttachments = ns.Integer(ATTACHMENTS_MAX_RECEIVE, 1, 24)
    if not maxAttachments then return end
    local items, complete = {}, total == visible and visible <= 100
    for mail = 1, math.min(visible, 100) do
        for slot = 1, maxAttachments do
            local read, name, id, _, count = ns.Call(GetInboxItem, mail, slot)
            if not read or ns.IsSecret(name) or ns.IsSecret(id) or ns.IsSecret(count) then
                complete = false
            elseif name ~= nil or id ~= nil or (count ~= nil and count ~= 0) then
                local itemId = ns.Integer(id, 1) or ns.LinkID(ns.Read(GetInboxItemLink, "string", mail, slot), "item")
                local quantity = ns.Integer(count, 1)
                if itemId and quantity and #items < 256 then
                    items[#items + 1] = { itemId = itemId, quantity = quantity, location = string.format("mail:%d:%d", mail, slot) }
                else
                    complete = false
                end
            end
        end
    end
    ns.SetSection("mail", { completeness = complete and "complete" or "partial", items = items })
end

ns.Capability("mail", function() return type(GetInboxNumItems) == "function" and type(GetInboxItem) == "function" end)
ns.Observe("mail", capture, "MAIL_INBOX_UPDATE")
