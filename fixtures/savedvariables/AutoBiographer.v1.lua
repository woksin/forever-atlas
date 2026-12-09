-- Synthetic per-character AutoBiographer SavedVariables: no real character, player or account data.
-- Shape follows AaronV-T/AutoBiographer at 527bee0470d2d93ea0191bd22d42d3420795493e (see docs/integrations/autobiographer.md).
AUTOBIOGRAPHER_INFO_CHAR = {
	["DatabaseVersion"] = 25,
	["PlayerGuid"] = "Player-0000-SYNTHETIC1",
}
AUTOBIOGRAPHER_CATALOGS_CHAR = {
	["UnitCatalog"] = {
		[1234] = { ["Id"] = 1234, ["Name"] = "Synthetic Boar", ["UType"] = 0 },
		[5678] = { ["Id"] = 5678, ["Name"] = "Synthetic Rival", ["UType"] = 2 },
		[9012] = { ["Id"] = 9012, ["Name"] = "Synthetic Pet", ["UType"] = 1 },
	},
}
AUTOBIOGRAPHER_EVENTS_CHAR = {
	{ ["Timestamp"] = 1760000000, ["Type"] = 2, ["SubType"] = 6, ["LevelNum"] = 2, ["Coordinates"] = { ["MapId"] = 1, ["X"] = 50.5, ["Y"] = 60.5 } },
	{ ["Timestamp"] = 1760000100, ["Type"] = 8, ["SubType"] = 12, ["ZoneName"] = "Synthetic Vale" },
	{ ["Timestamp"] = 1760000200, ["Type"] = 8, ["SubType"] = 11, ["SubZoneName"] = "Synthetic Hollow" },
	{ ["Timestamp"] = 1760000300, ["Type"] = 12, ["SubType"] = 8, ["QuestId"] = 100, ["QuestTitle"] = "Synthetic Errand", ["XpGained"] = 250, ["MoneyGained"] = 30 },
	{ ["Timestamp"] = 1760000400, ["Type"] = 1, ["SubType"] = 7, ["KillerCuid"] = 1234, ["KillerLevel"] = 3 },
	{ ["Timestamp"] = 1760000500, ["Type"] = 1, ["SubType"] = 7, ["KillerCuid"] = 5678, ["KillerLevel"] = 5 },
	{ ["Timestamp"] = 1760000600, ["Type"] = 1, ["SubType"] = 7, ["KillerCuid"] = 9012, ["KillerLevel"] = -1 },
	{ ["Timestamp"] = 1760000700, ["Type"] = 1, ["SubType"] = 7, ["EnvironmentalType"] = "Drowning" },
	{ ["Timestamp"] = 1760003600, ["Type"] = 2, ["SubType"] = 6, ["LevelNum"] = 3 },
	{ ["Timestamp"] = 1760003600, ["Type"] = 2, ["SubType"] = 6, ["LevelNum"] = 3 },
	{ ["Timestamp"] = 1760007200, ["Type"] = 7, ["SubType"] = 0, ["BossId"] = 4887, ["BossName"] = "Synthetic Warden" },
	{ ["Timestamp"] = 1760007300, ["Type"] = 7, ["SubType"] = 2, ["Cuid"] = 1234 },
	{ ["Timestamp"] = 1760007400, ["Type"] = 14, ["SubType"] = 10, ["SpellId"] = 133 },
	{ ["Timestamp"] = 1760007500, ["Type"] = 2, ["SubType"] = 6, ["LevelNum"] = "four" },
}
