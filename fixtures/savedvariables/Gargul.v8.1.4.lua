-- Synthetic SavedVariables matching the v8.1.4 writer; no player data.
GargulDB = {
    AwardHistory = {
        ["synthetic-checksum"] = {
            awardedTo = "DemoJuniper-ExampleRealm",
            itemID = 19019,
            timestamp = 1735689600,
            received = false,
            OS = true,
            awardedBy = "SyntheticAwarder-ExampleRealm",
            BRCost = 0,
            GDKPCost = 0,
            instance = {}, -- Unknown extensions must not drift or become evidence.
            response = "Greed",
            note = "SyntheticAwardNote",
        },
        ["short-name-checksum"] = {
            awardedTo = "DemoJuniper", itemID = 6948, timestamp = 1735689600,
            received = true, OS = false, awardedBy = "SyntheticAwarder-ExampleRealm",
        },
    },
    SoftRes = {
        MetaData = { id = "SyntheticRaid", importedAt = 1735689600, raidStartsAt = 1735776000, updatedAt = 1735862400 },
        SoftReserves = {
            { class = "WARRIOR", name = "demojuniper", note = "SyntheticReserveNote", plusOnes = 0, Items = { 18832, 18832, 19352 } },
            { class = "WARRIOR", name = "demoalder", plusOnes = 1, Items = { 17182, 17182 } }, -- Ambiguous: count the row once.
            { class = "WARRIOR", name = "DemoAlder-ExampleRealm", plusOnes = 0, Items = { 18832 } },
            { class = "MAGE", name = "SyntheticStranger", plusOnes = 0, Items = { 17063 } },
        },
        HardReserves = { { id = 17182, ["for"] = "DemoJuniper", note = "SyntheticHardNote" } },
    },
}
