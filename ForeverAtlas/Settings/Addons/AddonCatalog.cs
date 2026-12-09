using ForeverAtlas.Accounts.Import.DataStore;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Market.Providers.SavedPrices;
using ForeverAtlas.Progression.Gear.GearSets;

namespace ForeverAtlas.Settings.Addons;

/// <summary>
/// A known addon, as researched in docs/product/ADDON_LANDSCAPE.md.
/// </summary>
/// <param name="Name">The display name.</param>
/// <param name="Category">The kind of addon.</param>
/// <param name="Overlap">How the addon overlaps with Forever Atlas features.</param>
/// <param name="Adapter">Whether Forever Atlas reads this addon's data.</param>
/// <param name="Licence">The licence note from the research. Unverified means unverified, not unlicensed.</param>
/// <param name="OverlapGroup">Addons in one group record the same data and must never be summed.</param>
/// <param name="Backlog">The backlog item that tracks the adapter, if any.</param>
/// <param name="ImportPath">The app route, with an optional anchor, where the addon's data is imported. Only set for supported adapters.</param>
/// <param name="SourceRevision">Pinned upstream revision for the documented schema.</param>
/// <param name="SavedVariablesSchema">Exact fields read, or the fields investigated and reason support is blocked.</param>
public record KnownAddon(string Name, string Category, string Overlap, AdapterStatus Adapter, string Licence, string? OverlapGroup = null,
    string? Backlog = null, string? ImportPath = null, string? SourceRevision = null, string? SavedVariablesSchema = null);

/// <summary>
/// A static table of addons known to the research snapshot, matched by addon folder name (case-insensitive).
/// Folder names that are not listed are shown as installed but unknown; a folder name this table guesses wrong
/// simply does not match.
/// </summary>
public static class AddonCatalog
{
    public const string Inventory = "inventory";
    public const string Market = "market";
    public const string Guides = "guides";
    internal const string GatherMateImportPath = "/farming#import-gathermate2";
    internal const string BagSyncImportPath = "/settings#import-bagsync";
    const string JournalatorRevision = "5ae5814283c2fab31a2ffaa91a22f7d97508f313";
    const string JournalatorSchema = "JOURNALATOR_LOGS.Version = 1; source.{character,realm,faction}; Invoices[].{invoiceType,itemName,playerName,value,count,deposit,consignment,time,source,itemLink}; Failures[].{failedType,itemName,count,time,source,itemLink}; Posting[].{itemName,buyout,bid,count,deposit,time,itemLink,source}. Counterparty and faction not imported. Archives not supported.";

    static readonly (string[] Folders, KnownAddon Addon)[] Entries =
    [
        (["ForeverAtlas"], new("Forever Atlas", "Companion addon", "Observes characters, bags, bank, mail and more; the source this app is built for.", AdapterStatus.Supported, "This project (MIT)", null, null, "/settings#import-atlas")),
        (["AltsForever", "AltsForever_Camelot"], new("Alts Forever", "Alts and inventory", "Records characters, bags, bank, mail, professions and cooldowns; Atlas imports it and defers to it in tooltips.", AdapterStatus.Supported, "MIT (GitHub API)", Inventory, null, "/settings#import-atlas")),
        (["AltStable"], new("AltStable", "Alts and inventory", "Imports raid lockouts from locally scanned characters; no instance-entry history.", AdapterStatus.Supported, "MIT (pinned repository LICENSE)", Inventory, "B-314", "/settings#import-atlas")),
        (["NovaInstanceTracker"], new("Nova Instance Tracker", "Lockouts and instance entries", "Imports dungeon and raid entries and saved lockouts from the pinned Forever release 2.38.", AdapterStatus.Supported, "Unverified; reference-only Wago release", null, "B-314", "/settings#import-atlas")),
        (["NovaWorldBuffs"], new("NovaWorldBuffs", "World buff timers", "Imports the world buff timer times and per-character buffs it recorded, as dated observations. Whether Forever has these buffs is unverified.", AdapterStatus.Supported,
            "Unverified; reference-only Wago release", null, null, "/settings#import-atlas",
            NovaWorldBuffsSavedVariablesNormalizer.Revision, "NWBdatabase.global[realm][faction]: rendTimer, onyTimer, nefTimer, zanTimer, *Yell, *NpcDied, flower1-10, layers, timerLog; " +
            "myChars[name].lo and buffs[name].type/timeLeft/spellID/track. See docs/integrations/novaworldbuffs.md")),
        (["ForeverAlts"], new("Forever Alts", "Alts and inventory", "Character summary, gear, recipes, reputation and lockouts.", AdapterStatus.Planned, "MIT (two repositories exist; confirm which one is installed)", Inventory, "B-318")),
        (["Syndicator", "Baganator"], new("Syndicator / Baganator", "Bags and inventory", "Tracks bags, bank, mail, auctions, guild banks and gold for all characters.", AdapterStatus.Supported, "Unverified", Inventory, "B-313", "/settings#import-syndicator")),
        (["BagSync"], new("BagSync", "Alts and inventory", "Item counts across characters, gold, currencies and professions.", AdapterStatus.Supported, "Unclassified on GitHub; read the LICENSE", Inventory, "B-313", BagSyncImportPath)),
        (["Altoholic", "Altoholic_Forever", "DataStore"], new("Altoholic (Forever edition)", "Alts and inventory", "Bags, gear, professions, reputations, quests and auctions through DataStore modules.", AdapterStatus.Supported,
            "All Rights Reserved (upstream notice); reference only", Inventory, null, "/settings#import-datastore",
            DataStoreFiles.Revision, "DataStore_CharacterIDs.Set/List; Containers_Characters.Containers and Containers_Banks slots; " +
            "Characters_Info.money; Mails_Characters.Mails; Auctions_AuctionsList; Currencies_Characters.Totals (DataStore_ prefixes). See docs/integrations/datastore.md")),
        (["Bagnon"], new("Bagnon", "Bags", "Combined bag window that remembers other characters. Display layer.", AdapterStatus.None, "Unverified")),
        (["Pawn"], new("Pawn", "Gear stat weights", "Paste or copy Pawn v1 scale tags in Progression → Upgrades. No SavedVariables or connector import.",
            AdapterStatus.None, "CC BY-NC-ND 3.0 (upstream readme); no addon code or assets reused.", Backlog: "B-106",
            SourceRevision: "VgerMods/Pawn@53c7daae935cee0d7fb073c5d0ccca403e5f1e42")),
        (["Auctionator"], new("Auctionator", "Auction and economy", "Posting, price tracking and shopping lists. Atlas tooltips already defer to it; Atlas imports its price scans from the Market sources tab.", AdapterStatus.Supported, "Unverified (source repository not reachable)", Market, "B-311", "/market?tab=sources")),
        (["TradeSkillMaster"], new("TradeSkillMaster", "Auction and economy", "Rule-based posting, crafting queues and a gold ledger.", AdapterStatus.None,
            "v4.15.9: All Rights Reserved; permission for local price ingestion unclear. No import (ADR 0114).", Market, "B-325")),
        (["Auctioneer"], new("Auctioneer Suite", "Auction and economy", "Classic-era scan, appraise and post. Only the pinned Classic Era Auc-ScanData module is supported for import.", AdapterStatus.None, "Other builds not reviewed (ADR 0114).", Market, "B-325")),
        (["Auc-ScanData"], new("Auctioneer Suite (Classic Era scan data)", "Auction and economy", "Dated unit buyout asks from the v1.15.9.2 Classic Era compatibility port only; not the Forever port.",
            AdapterStatus.Supported, "GPL-2.0; no addon code or data bundled.", Market, "B-325", "/settings#import-auctioneer",
            AuctioneerScanProvider.Revision, "AucScanData.Version 1.4; scans[realm_faction].ropes (literal scan rows)")),
        (["AuctionDB", "AHDB"], new("Auction House DataBase", "Auction and economy", "Dated full-scan asks from the Forever v2.8.3 file only.",
            AdapterStatus.Supported, "Source declares LGPL-3.0; root LICENSE is GPL-3.0. No addon code or data bundled.", Market, "B-325", "/settings#import-ahdb",
            AuctionHouseDatabaseScanProvider.Revision, "AuctionDBForeverSaved.houses[key].items[numericItemId] and .scans")),
        (["Journalator"], new("Journalator", "Ledger", "Legacy uncompressed auction sales, purchases, postings and failures; Atlas auction mail takes precedence. Current archives are not supported.",
            AdapterStatus.Supported, "MIT (upstream LICENSE at tag 0.48); no addon code or assets reused.", null, "B-102", "/settings#import-journalator",
            JournalatorRevision, JournalatorSchema)),
        (["Questie", "Questie_Forever"], new("Questie", "Questing", "Imports Questie's completion flags only, without active log, names or timestamps.",
            AdapterStatus.Supported, "Mixed contributor permissions; GPLv3 where covered, otherwise treat as All Rights Reserved. No upstream content reused.",
            Guides, "B-315", "/settings#import-quests", QuestProgressFile.QuestieRevision, "QuestieConfig.char[character].complete[questId] = true")),
        (["RXPGuides"], new("RestedXP Guides", "Questing", "Imports XP-awarding quest turn-ins recorded by the leveling tracker, not guide progress or routes.",
            AdapterStatus.Supported, "CC BY-NC-SA 4.0 (public source); no guide content reused.", Guides, "B-315", "/settings#import-quests",
            QuestProgressFile.RestedXpRevision, "RXPCTrackingData.profileKeys[character] → profiles[profile].trackedGuid, levelsArchive, levels[level].quests[zone][questId] = xpReward")),
        (["Guidelime", "Guidelime_Camelot"], new("Guidelime", "Questing", "Blocked: checklist state is not a quest log or completion history; recordings are account-wide.",
            AdapterStatus.None, "All Rights Reserved per the TOC; no upstream content reused.", Guides, "B-315",
            SourceRevision: "07d634a34cf5e53ae067e49700ef544fbad5b85e", SavedVariablesSchema: "No imported fields. Reviewed GuidelimeDataChar.progress[guide][step].stepText / completed / skip and GuidelimeData.recordedSteps")),
        (["AllTheThings"], new("AllTheThings", "Collections", "Reads ATTCharacterData[GUID] and ATTAccountWideData category ID maps (BattlePets, Factions, FlightPaths, Mounts, Quests, Spells, Toys); character name, realm and TimeStamps by category when present. Pinned source: ATTWoWAddon/AllTheThings@ee629c531431370afd0dc8b3d0b69dc4d0690f0c.", AdapterStatus.Supported, "MIT (upstream LICENSE)", null, "B-320", "/guide#allthethings")),
        (["AutoBiographer"], new("AutoBiographer", "Character journey", "Life log of levels, kills, travel and notes.", AdapterStatus.Supported, "No licence detected", null, "B-323", "/characters")),
        (["ItemRack"], new("ItemRack", "Gear sets", "Imports each saved set's slots and item ids for one chosen character. Enchants, suffixes, runes, icons, events and queues are not kept.",
            AdapterStatus.Supported, "No licence stated in the pinned repository; treated as All Rights Reserved. Source read only; no addon code or assets reused.",
            null, null, "/progression?tab=gear", GearSetFile.ItemRackRevision, GearSetFile.ItemRackSchema)),
        (["Outfitter"], new("Outfitter", "Gear sets", "Imports each outfit's slots and item ids for one chosen character. Outfits flagged as stored in the game's equipment manager are skipped.",
            AdapterStatus.Supported, "MIT (upstream LICENSE); no addon code or assets reused.",
            null, null, "/progression?tab=gear", GearSetFile.OutfitterRevision, GearSetFile.OutfitterSchema)),
        (["GatherMate2"], new("GatherMate2", "Farming and gathering",
            "Manual base SavedVariables import, pinned to Nevcairiel/GatherMate2 1.52.7 (b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831). " +
            "GatherMate2HerbDB, GatherMate2MineDB, GatherMate2FishDB, GatherMate2GasDB, GatherMate2TreasureDB, GatherMate2ArchaeologyDB and GatherMate2LoggingDB " +
            "store [uiMapID][packed coordinate] = node type ID within the category. For normalized X or Y, q(v) = floor(min(v, 0.9999) × 10,000 + 0.5); " +
            "packed = q(X) × 1,000,000 + q(Y) × 100. Atlas shows map and node type IDs and ignores GatherMate2DB settings.",
            AdapterStatus.Supported, "LICENSE.txt: GPL-2.0-or-later; TOC X-License: ARR. No addon code or data packs bundled.", null, "B-319", GatherMateImportPath)),
        (["GatherMate2_Data"], new("GatherMate2 Data", "Farming and gathering", "Separate node data pack; Atlas does not read or bundle it directly.", AdapterStatus.None, "Unverified data pack provenance")),
        (["Routes"], new("Routes", "Farming and gathering", "In-game route lines between nodes. Atlas does not duplicate in-game routing.", AdapterStatus.None, "Unverified")),
        (["LootAppraiserReloaded"], new("LootAppraiser Reloaded", "Farming", "Saved session timings and loot estimate via LALootDB.global.sessions (id, player, startTime, endTime, duration, totalValue; dbVersion 2 when present). Pinned source: berickus/LootAppraiserReloaded@cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc.", AdapterStatus.Supported, "CC BY 4.0 (distribution listing; no root licence file at pin)", null, "B-317", "/farming")),
        (["LootAppraiser"], new("LootAppraiser", "Farming", "Legacy addon; not the supported Reloaded session history.", AdapterStatus.None, "Unverified")),
        (["Gathering"], new("Gathering", "Farming", "Gathering 2.89 for Forever saves cumulative GatheringStats, not individual sessions. No fields imported.", AdapterStatus.None, "All Rights Reserved (Wago)", null, "B-317")),
        (["KiwiFarm"], new("Kiwi Farm", "Farming", "michaelnpsp/KiwiFarm 2.29 merges finished KiwiFarmDB sessions into totals without stable session rows. No fields imported.", AdapterStatus.None, "GPL-3.0 (upstream licence)", null, "B-317")),
        (["AtlasLootClassic", "AtlasLootClassic_Forever"], new("AtlasLoot Classic", "Loot tables", "Loot tables and BiS lists shipped as addon data. Atlas has no loot source data yet.", AdapterStatus.None, "GPL-2.0: its data cannot be bundled into MIT code")),
        (["Attune"], new("Attune", "Attunements", "Attunement chains. Atlas has an attunements import section but the addon does not export it yet.", AdapterStatus.None, "Unverified")),
        (["TomTom", "HandyNotes"], new("TomTom / HandyNotes", "Maps", "Waypoint arrow and map pins. Link-out only.", AdapterStatus.None, "Unverified")),
        (["DBM-Core", "BigWigs", "Details", "ThreatClassic2"], new("Boss timers and damage meters", "Raids and combat", "Out of scope for Atlas; combat addons are restricted by the game's secret values.", AdapterStatus.None, "Varies"))
    ];

    static readonly Dictionary<string, KnownAddon> ByFolder = Entries
        .SelectMany(entry => entry.Folders.Select(folder => (folder, entry.Addon)))
        .ToDictionary(pair => pair.folder, pair => pair.Addon, StringComparer.OrdinalIgnoreCase);

    public static KnownAddon? Find(string folder) => ByFolder.GetValueOrDefault(folder);
}
