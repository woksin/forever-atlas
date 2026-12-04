-- Synthetic export: no real account or character identifiers.
--[==[ Exported after the bank was closed. ]==]
ForeverAtlasDB = {
    schema = 1,
    addonVersion = "0.1.0",
    accountToken = "fixture-account-01",
    deviceId = "fixture-device-01",
    exportGeneration = 7,
    gameBuild = [=[1.0.0 (fixture)]=],
    exportedAt = 1764849600,
    futureMetadata = false,
    characters = {
        ["synthetic-player-token-1"] = {
            name = "Fixture Mage", class = "MAGE", race = "Human", level = 35, faction = "Alliance",
            observedAt = 1764849500,
            sections = {
                bags = { completeness = "complete", observedAt = 1764849500, items = {
                    [1] = { itemId = 0x10D2; location = "bag:0:2"; quantity = 20; },
                }; },
                bank = { completeness = "unknown" },
                equipment = { completeness = "complete", observedAt = 1764849500, slots = { { slot = 1, itemId = 1234 } } },
                professions = { completeness = "partial", skills = { { professionKey = "tailoring", skill = 225, maxSkill = 300 } } },
                money = { completeness = "complete", observedAt = 1764849500, copper = 0 },
            };
        },
        ["synthetic-player-token-2"] = {
            name = [[Fixture Priest]], class = "PRIEST", level = 12, ruleset = "unrecognized-local-value",
            observedAt = 1764849300,
            sections = {
                bank = { completeness = "complete", observedAt = 1764849300, items = {} },
                money = { completeness = "partial", observedAt = 1764849300, copper = nil },
            },
        },
    },
};
