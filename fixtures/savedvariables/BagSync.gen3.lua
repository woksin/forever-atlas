-- Synthetic fixture: no private SavedVariables copied. Shape read from BagSync commit f9c72bc7c6c19ff7bd40258b04c1bfbcbeed0c0c (v20.52, forceDBReset§ = 3).
-- Characters, guild and currency names are invented placeholders. Guild, account-wide bank, equipment and reagent entries are present only to prove they are skipped.
BagSyncDB = {
["forceDBReset§"] = 3,
["options§"] = { ["addonversion"] = "20.52", ["unitDBVersion"] = { ["auction"] = 1 } },
["blacklist§"] = {},
["whitelist§"] = {},
["savedsearch§"] = {},
["warband§"] = { ["tabs"] = { { "4306;3" } }, ["money"] = 5 },
["Forever PvE"] = {
["Demo Juniper"] = {
["money"] = 240001,
["class"] = "MAGE", ["class_id"] = 8, ["local_class_name"] = "Synthetic Mage",
["race"] = "Gnome", ["race_id"] = 7, ["gender"] = 3, ["faction"] = "Alliance",
["guid"] = "Player-0-00000000", ["realmKey"] = "?", ["rwsKey"] = "?",
["guild"] = "Synthetic Guild©", ["guildrealm"] = "Forever PvE",
["bag"] = {
[0] = { "4306;20", "2589;3" },
{ "6948", "99999999999;1;petdata=1" }, -- [1]
{}, -- [2]
},
["bank"] = {
[-1] = { "4306;5" },
[5] = {},
},
["reagents"] = { [-3] = { "2589;9" } },
["equip"] = { "5069", "2589;1;bonus=1:2" },
["equipbags"] = { ["bag"] = { "4496;1;bagslot=1" }, ["bank"] = {} },
["mailbox"] = { "2589;4;mailexp=1798977600" },
["auction"] = {
["bag"] = { "4306;10;auction=1798891200|aid=7001", "2589;2;aid=7002|auction=1798894800" },
["count"] = 2,
["lastscan"] = 1798761600,
},
["currency"] = {
[1901] = { ["name"] = "Synthetic Token", ["header"] = "Synthetic Header", ["count"] = 12, ["icon"] = 134400 },
[1902] = { ["name"] = "Synthetic Empty", ["header"] = "Synthetic Header", ["count"] = 0, ["icon"] = 134400 },
},
["professions"] = {},
},
["Demo Alder"] = {
["money"] = 0,
["class"] = "DRUID", ["faction"] = "Horde", ["guid"] = "Player-0-00000001",
["bag"] = { [0] = { "2589;7", "0;2" } },
["mailbox"] = {},
["auction"] = { ["bag"] = {}, ["count"] = 0 },
["currency"] = {},
["professions"] = {},
},
["Demo Rowan"] = {
["money"] = 0,
["class"] = "ROGUE", ["faction"] = "Horde", ["guid"] = "Player-0-00000002",
["currency"] = {},
["professions"] = {},
},
["Synthetic Guild©"] = {
["tabs"] = { { "4306;40" } },
["money"] = 100, ["faction"] = "Alliance", ["realmKey"] = "?", ["rwsKey"] = "?",
},
},
}
