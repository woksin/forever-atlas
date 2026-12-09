local _, ns = ...

local function realmKey(realm)
    realm = ns.Plain(realm, 128)
    return realm and realm:gsub("%s", ""):lower()
end

local function currentRealm()
    return ns.Plain(ns.Read(GetNormalizedRealmName, "string"), 128) or ns.Plain(ns.Read(GetRealmName, "string"), 128)
end

function ns.OwnMailCharacter(address)
    address = ns.Plain(address, 193)
    if not address then return end
    local name, realm = address:match("^%s*([^%s%-]+)%s*%-%s*(.-)%s*$")
    if not name then
        name, realm = address:match("^%s*([^%s%-]+)%s*$"), currentRealm()
    end
    realm = realmKey(realm)
    if not name or not realm then return end
    name = name:lower()
    local matched
    for key, own in pairs(ns.db.knownCharacters) do
        if own.name:lower() == name and realmKey(own.realm) == realm then
            if matched then return end -- An ambiguous address is not evidence of ownership.
            matched = key
        end
    end
    if matched then
        local own = ns.db.knownCharacters[matched]
        return matched, own.name, own.realm
    end
end

function ns.InitializeOwnMailRoster()
    if type(ns.db.knownCharacters) == "table" then return end
    ns.db.knownCharacters = {}
    -- Earlier versions saved addresses before resolving ownership. Do not carry any of those rows forward.
    for key, character in pairs(ns.db.characters) do
        if type(character) == "table" and type(character.sections) == "table" and character.sections.outgoingMail then
            ns.ShrinkStoredSection(key, "outgoingMail")
        end
    end
    ns.Touch()
end

ns.ObserveEvent("outgoingMail", "PLAYER_LOGIN", function()
    if not ns.Enabled("identity") then return end
    ns.CaptureIdentity()
    local key = ns.LiveCharacterKey()
    local name, realm = ns.character and ns.Plain(ns.character.name, 64), currentRealm()
    if not key or not name or not realm then return end
    local own = ns.db.knownCharacters[key]
    if own and own.name == name and own.realm == realm then return end
    ns.db.knownCharacters[key] = { name = name, realm = realm }
    ns.Touch()
end)
