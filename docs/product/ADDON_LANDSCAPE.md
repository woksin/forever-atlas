# Addon landscape and holistic opportunities

Research snapshot, 5 December 2026. Purpose: decide what Forever Atlas should import from, defer to or leave to the popular WoW Forever addons, and which new slices are worth building. Priorities are recorded in [BACKLOG](BACKLOG.md) (B-311 to B-326; Batch 7 additions B-415 to B-430 are researched in sections 4.9 to 4.16; Batch 8 additions B-431 to B-443 in sections 4.17 to 4.22; Batch 9 additions B-444 to B-456 in sections 4.23 to 4.26); delivery state is in [STATUS](../STATUS.md). Nothing here is tested against a live Forever client.

## 1. Method and evidence limits

| Source | Used for | Limit |
| --- | --- | --- |
| [Wago Addons](https://addons.wago.io/addons/auctionator) project pages | Project metadata: "supported Forever patch" (`1.60.1`), source repository link, Wago-only download count | Wago counts are not CurseForge counts. Page data is embedded JSON, read as-is. |
| [WoW Forever Addons](https://wowforeveraddons.com/) (unofficial fan site, [categories](https://wowforeveraddons.com/category/professions)) | "Downloads on CurseForge as of 26 Nov 2026" per project, Forever file version, one-line descriptions, per-category lists | Third party, affiliate links to RestedXP, statuses self-reported. Counts are project lifetime totals across all game flavors, not Forever downloads. |
| GitHub: TOC files and repository metadata (`raw.githubusercontent.com`, GitHub API) | `## Interface`, `## SavedVariables`, licence fields | A licence shown as "none/NOASSERTION" means GitHub could not classify it, not that the project is unlicensed. Read the repository `LICENSE` before any reuse. |
| [Wikipedia: World of Warcraft: Forever](https://en.wikipedia.org/wiki/World_of_Warcraft:_Forever) | What WoW Forever is | Encyclopedia summary, not a Blizzard primary source. |
| [CurseForge](https://www.curseforge.com/wow/addons/auctionator) | Intended primary source | **Not verified.** Automated requests return HTTP 403 (checked for the project page and search). Every CurseForge number below is relayed by the fan site above. |

Not covered: a CurseForge "Classic Era", "Anniversary" or "Hardcore" category browse (blocked). Classic-family support is only inferred from multi-interface TOC lines (for example `11509` Classic Era, `20506` TBC, `50504` Mists, `16001` Forever). No claim is made about popularity on those flavors, and nothing was verified about a Hardcore ruleset in WoW Forever (see section 5).

## 2. What WoW Forever is, and what CurseForge lists

- Verified (secondary): Blizzard's alternate branch of the original 2004 game with new zones, quests, dungeons and raids, level cap 60, announced 12 September 2026, beta from 17 September, released 4 November 2026 ([Wikipedia](https://en.wikipedia.org/wiki/World_of_Warcraft:_Forever)).
- Verified (secondary): addon authors use Interface `16001`; CurseForge and Wago list the game version as `1.60.1`; Forever ships the retail binary and is told apart by the `_forever_` install folder; the API is the modern Mainline API with combat "secret values", not the Classic API ([addon API notes](https://wowforeveraddons.com/articles/wow-forever-addon-api)). Wago pages independently show `supported_forever_patches: ["1.60.1"]`, for example [Auctionator](https://addons.wago.io/addons/auctionator).
- Verified (GitHub TOCs): `## Interface: 16001` in [Questie_Forever.toc](https://raw.githubusercontent.com/Questie/Questie/HEAD/Questie_Forever.toc), [AltsForever_Camelot.toc](https://raw.githubusercontent.com/KadmaiDev/AltsForever/HEAD/AltsForever_Camelot.toc), [AutoBiographer.toc](https://raw.githubusercontent.com/AaronV-T/AutoBiographer/HEAD/AutoBiographer.toc), [AltStable.toc](https://raw.githubusercontent.com/Spotnick2/AltStable/HEAD/AltStable.toc). This matches our `ForeverAtlas.toc`. Authors also use `## Interface-Camelot`, a `_Camelot.toc` file suffix and `WOW_PROJECT_CAMELOT` (same API note; [Guidelime-Camelot.toc](https://raw.githubusercontent.com/max-ri/Guidelime/HEAD/Guidelime/Guidelime-Camelot.toc)). "Camelot" looks like the internal project name.
- Not verifiable here: a "WoW Forever" game-version tag as shown on CurseForge's own filter (the CurseForge site was unreachable). The fan site says CurseForge's desktop app needs an update and the `_forever_` folder selected ([guide](https://wowforeveraddons.com/articles/wow-forever-not-showing-in-curseforge)); the guide's author notes it was written before launch.
- Forever-specific mechanics seen in addon descriptions (not Blizzard sources): Legacy points and challenges, Well Rested rank, library books, "rulesets" (such as "Normal") and faction grouping, a limit of 10 dungeon or raid entries per hour per game account, and blank realm names after the 20 November hotfix ([Alts Forever README](https://raw.githubusercontent.com/KadmaiDev/AltsForever/HEAD/README.md), [Altoholic article](https://wowforeveraddons.com/articles/altoholic-wow-forever), [addon API notes](https://wowforeveraddons.com/articles/wow-forever-addon-api)). Each needs live-client confirmation before Forever Atlas relies on it.

## 3. Coexistence principle

Complement popular addons; do not rebuild their in-game panels. The in-game addon stays an observer plus a cached advice reader (see [addon README](../../addon/ForeverAtlas/README.md)). Rules for every row below:

1. Read another addon's SavedVariables only from a file the user picked or an installation the user approved, through the bounded parser, with a pinned-schema adapter and a consented fixture (MASTER_SPEC section 10).
2. Treat adapter output as third-party evidence with provenance and age. Never sum two trackers that overlap (Alts Forever, Syndicator, BagSync, Altoholic all record bags).
3. Do not copy, bundle or link GPL or all-rights-reserved code or data into this MIT project without licence review. Reading a user's own installed copy of a file is a separate question and needs the same review.
4. Do not reimplement combat, threat, boss-timer or damage-meter features. Forever applies retail "secret value" restrictions in combat ([addon API notes](https://wowforeveraddons.com/articles/wow-forever-addon-api)); this is a non-goal in MASTER_SPEC section 3.
5. Extend `Integrations/Coexistence.lua` (currently Auctionator, Syndicator, Alts Forever) only when a new overlap exists in our tooltips.

## 4. Landscape by category

CurseForge download counts are the fan site's "as of 26 Nov 2026" figures: lifetime, all flavors. "Forever file" is the version string shown for the Forever build. "SV" lists SavedVariables names read from the TOC where verified; otherwise it says unverified.

### 4.1 Auction and economy

| Addon | What it does | Popularity | SavedVariables a companion could read | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Auctionator](https://addons.wago.io/addons/auctionator) (plusmouse / TheMouseNest) | One-click posting, price tracking, shopping lists. Forever file 357 ([fan site](https://wowforeveraddons.com/category/auction)) | Wago 269,745 downloads | Price history and shopping lists exist; **variable names unverified** (source repo returns 404 on GitHub, so TOC was not read) | GitHub repo not reachable; licence unverified. A third-party mirror claims GPL-3.0, not authoritative. | Tooltip deferral exists. Manual price import from a user-chosen file exists behind an **unverified** format detector ([integration notes](../integrations/auctionator-scan.md)); it has never read a real Forever file. |
| [TradeSkillMaster](https://addons.wago.io/addons/tradeskillmaster) (Sapu94 file v4.15.9) | Rule-based posting, crafting queues, gold ledger | Wago 1,074,862 downloads | Unverified. Historically its price data arrives via a separate desktop app; confirm before assuming a local file | No public source link on Wago; terms unreviewed | No coverage. Treat as terms review first (B-325). |
| [Auctioneer Suite](https://wowforeveraddons.com/category/auction) (crediar, 4.0.10) | Classic-era scan, appraise, post | 217k on CurseForge (fan site) | Unverified | Unverified | No coverage. |
| [Auction House DataBase](https://wowforeveraddons.com/category/auction) (mooreatv, v2.8.3) | Full scans, price history graphs | n/a | Unverified | Unverified | No coverage. |
| [Journalator](https://github.com/TheMouseNest/Journalator) | Ledger of auction sales, vendor trades, crafting orders, loot, mail | Wago 2,503 | `JOURNALATOR_CONFIG`, `JOURNALATOR_LOGS`, `JOURNALATOR_ARCHIVE`, `JOURNALATOR_ARCHIVE_TIMES` ([TOC](https://raw.githubusercontent.com/TheMouseNest/Journalator/HEAD/Journalator/Journalator.toc), Interface line includes `16001`). Archive is compressed (LibDeflate, LibSerialize embedded), so a pure Lua-literal parser is not enough | MIT (GitHub API) | Ledger is manual plus farm cash only. Already planned as B-102. Needs a decode step for the archive. |
| [AHledger](https://addons.wago.io/addons/ahledger) | Tooltip prices, crafting margins, session gold | Wago 281 | Unverified | Unverified | Companion terms for its data are unreviewed (R31 in MASTER_SPEC). |
| [MyAccountant](https://wowforeveraddons.com/category/auction), [Price Answer](https://wowforeveraddons.com/category/auction) | Income by source and zone; price replies in chat | n/a | Unverified | Unverified | Low priority. |

### 4.2 Bags, inventory and alts

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Bagnon](https://wowforeveraddons.com/category/bags) (Jaliborc) | Combined bag window; remembers other characters | 174.5M CurseForge | Unverified | Unverified | None needed. Display layer. |
| [Baganator](https://addons.wago.io/addons/baganator) / [Syndicator](https://addons.wago.io/addons/syndicator) (plusmouse) | Category bags; Syndicator tracks bags, bank, mail, auctions, guild banks, gold, currencies for all characters and is Baganator's engine | 47.0M / 32.9M CurseForge; Wago 279,288 / 187,759 | Syndicator: **verified from the published release 294 package** (`SYNDICATOR_DATA` Version 2; GitHub repos 404), see [syndicator.md](../integrations/syndicator.md). Baganator unverified. Records auction listings and guild banks that Alts Forever does not, but **no observation times** | Syndicator: All Rights Reserved (reference only, no code copied). Baganator unverified | Tooltip deferral exists. Syndicator inventory adapter (B-313): bags, bank, mail, own auctions and money, user-confirmed character mapping, fill-only merge. Guild bank is skipped and counted; observed currency IDs and balances appear in Characters. Not compiled. |
| [BagSync](https://github.com/Xruptor/BagSync) (Xruptor) | Item counts across characters, gold, currencies, professions | 5.0M | `BagSyncDB` ([TOC](https://raw.githubusercontent.com/Xruptor/BagSync/HEAD/BagSync.toc), Interface includes `16001`) | All Rights Reserved (`LICENSE.md`; GitHub reports NOASSERTION): reference only, no code copied | **Verified from the public repository at commit `f9c72bc`** (v20.52): bags, bank, mail, own auctions (dated by `auction.lastscan`), money and named currencies import onto user-confirmed characters ([notes](../integrations/bagsync.md)); not compiled. Equipment, guild bank, reagent bank and professions are skipped. |
| [Alts Forever](https://github.com/KadmaiDev/AltsForever) (Kadmai) | Item counts in tooltips, overview (level, XP, rested, Legacy points, Well Rested, gold, professions, cooldowns, free slots, zone, played), bag and bank and mail viewer, search incl. craftable, lockouts and hourly instance count, mail expiry warning, cross-account sync, text export | n/a | `AltsForeverDB` ([TOC](https://raw.githubusercontent.com/KadmaiDev/AltsForever/HEAD/AltsForever_Camelot.toc)); item names optional, off by default ([README](https://raw.githubusercontent.com/KadmaiDev/AltsForever/HEAD/README.md)) | MIT (GitHub API) | First adapter, already built ([alts-forever.md](../integrations/alts-forever.md)). |
| [AltStable](https://github.com/Spotnick2/AltStable) (Spotnick) | Bags, banks, gold, gear, professions, recipes, lockouts | Wago 451 | `AltStableDB`, `AltStableConfig`, `AltStablePortraits`, `AltStableGoldHistory` ([TOC](https://raw.githubusercontent.com/Spotnick2/AltStable/HEAD/AltStable.toc)) | [MIT per pinned LICENSE](../integrations/altstable.md) | Read-only raid lockouts implemented; inventory adapter remains planned. |
| [Forever Alts](https://github.com/paradosi/ForeverAlts) (paradosi) | Character summary, gear, recipes, reputation, lockouts | n/a | `ForeverAltsDB` ([TOC](https://raw.githubusercontent.com/paradosi/ForeverAlts/HEAD/ForeverAlts.toc)) | MIT; a separate `nasroht/ForeverAlts` also exists, confirm which the CurseForge file maps to | Not built. Version 1.0.1, very new. |
| [Altoholic Forever edition + DataStore](https://github.com/Thaoky/Altoholic_Forever) (Thaoky) | Bags, gear, professions, reputations, quests, auctions via modular DataStore | n/a | Altoholic's own TOC only lists UI option variables; DataStore module variables **not verified** | GitHub: no licence detected | Not built. Known duplicate-character problem after the blank-realm hotfix ([article](https://wowforeveraddons.com/articles/altoholic-wow-forever)). |
| [Alts](https://github.com/Talryn/Alts) (Talryn) | Main-alt associations | Wago 1,060 | Unverified | Unverified | Possible source of "which characters are mine". Low. |

### 4.3 Questing and leveling

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Questie](https://github.com/Questie/Questie) + QuestieDB (Lawgon) | Quest givers, objectives on map. A Forever TOC exists (`Questie_Forever.toc`, v12.18.0) | Wago 833,529; QuestieDB 21.0M CurseForge | `QuestieConfig`, `QuestieProfilerEnabled`; per character `QuestieConfigCharacter` ([TOC](https://raw.githubusercontent.com/Questie/Questie/HEAD/Questie_Forever.toc)). Completed quest data is believed to sit in the per-character variable; **contents unverified** | GitHub: NOASSERTION. Do not bundle QuestieDB. | Importer for quests exists for our own addon section only. No Questie adapter. |
| [RestedXP Guides](https://github.com/RestedXP/RXPGuides) | Step-by-step guides, arrow. Free add-on, full Forever routes paid ([fan site](https://wowforeveraddons.com/category/questing)) | Wago 382,599 | `RXPData`, `RXPDB`, `RXPSettings`, `RXPString`; per character `RXPCData`, `RXPCTrackingData`, `RXPCComms`, `RXPCSettings` ([TOC](https://raw.githubusercontent.com/RestedXP/RXPGuides/HEAD/RXPGuides.toc)) | NOASSERTION; paid content: do not copy guide text (MASTER_SPEC non-goal) | Only link-out (B-212). Reading progress needs consent and schema pinning. |
| [Guidelime](https://github.com/max-ri/Guidelime) | Checklist guides that tick themselves; guide packs (TUGs, Sage) | Wago 16,483; 5.9M CurseForge | `GuidelimeData`, per character `GuidelimeDataChar` ([TOC](https://raw.githubusercontent.com/max-ri/Guidelime/HEAD/Guidelime/Guidelime-Camelot.toc)) | TOC says `X-License: All Rights Reserved`. No reuse of code or guides. | Link-out only. Progress read is possible, content is not ours. |
| [WoW-Pro Guides](https://addons.wago.io/addons/wow-pro-guides), Polestar, Follow The Arrow, Ding!, Adventure Guide Forever | More free guides. WoW-Pro Wago file last updated Nov 2023, but the fan site lists a 2026.11.21.A Forever file | 3.7M (WoW-Pro) | Unverified | NOASSERTION (WoW-Pro) | Guide competition is crowded; Atlas should not write step guides. |
| [Attune](https://wowforeveraddons.com/category/raid) (CixiDelmont), [BtWQuests](https://wowforeveraddons.com/category/questing), [Quest Completist](https://wowforeveraddons.com/category/collections) | Attunement chains, quest chain journal, quest completion by zone | 15.4M / 11.7M / 5.6M | Unverified | Unverified | Source for attunement progress (B-108). |
| [TomTom](https://addons.wago.io/addons/tomtom) | Waypoint arrow, `/way` | 1.56M Wago | n/a | Unverified | Link-out only (B-212). |
| [Forever Quest Tint](https://wowforeveraddons.com/category/questing), [Legacy Forever](https://wowforeveraddons.com/category/collections), [Library Books and More!](https://wowforeveraddons.com/category/maps) | Mark quests new in Forever; Legacy challenges on the map; library book progress | 857k / n/a / 1.1M | Unverified | Unverified | Shows which Forever-only systems players care about. Not covered by our model. |

### 4.4 Professions and crafting

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [SkillUp Forever](https://wowforeveraddons.com/category/professions) (cjber) | Skill-up chance, recipe costs, leveling route and shopping list in Forever's new Professions window | 3.4M | Unverified | Unverified | Overlaps our optimizer in-game; ours adds market and multi-character reserves. |
| [Profession Master](https://wowforeveraddons.com/category/professions), [Recipe Master](https://wowforeveraddons.com/category/professions), [Craft Compass](https://wowforeveraddons.com/category/tooltips), [Profession Shopping List](https://wowforeveraddons.com/category/professions) | Guild crafter lookup, recipes with sources, "what uses this item", reagent lists and cooldowns | 946k / n/a / n/a / n/a | Unverified | Unverified | Recipe source data exists in these addons. Our catalog is synthetic (STATUS Track B). |
| [What's Training?](https://wowforeveraddons.com/category/professions), TrainerSpells | Trainer spells and costs; recipes from trainers, drops, quests | 16.7M / 1.1M | Unverified | Unverified | Our training assistant (M7) is fixture-based. |
| [ProfessionsForever](https://www.curseforge.com/wow/addons/professionsforever) (GPLv3 per MASTER_SPEC) | Recipes, crafting transfers, cooldowns, disenchant | n/a | Not verified; the CurseForge page is unreachable and no GitHub repo was found by name search | GPLv3 claim is from MASTER_SPEC, not re-verified | Optional interoperability only (spec). |
| [CraftScan](https://github.com/stevin05/CraftScan) | Advertise and find crafters | Wago 32,964 | `CraftScan_DB` (TOC Interface `120105` only: no `16001` line, so Forever support is not shown by the TOC) | MIT | Out of scope. |
| [Disenchantry](https://wowforeveraddons.com/category/professions), [Better Fishing and others](https://wowforeveraddons.com/category/professions) | One-key disenchant and fishing | 721k / 6.7M | n/a | n/a | Do not duplicate. |

### 4.5 Collections, rares and tooltips

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [AllTheThings](https://github.com/ATTWoWAddon/AllTheThings) | Account-wide collection and completion tracker (quests, mounts, recipes and more, grouped by source) | 63.7M CurseForge; Wago 1,633,887 | `ATTCharacterData`, `ATTAccountWideData`, `AllTheThingsSavedVariables`, `AllTheThingsSettings`, `AllTheThingsAD`, `AllTheThingsProfiles`, `AllTheThingsAuctionData`, `AllTheThingsAuctionMarketData`, and others; Interface line includes `16001` ([TOC](https://raw.githubusercontent.com/ATTWoWAddon/AllTheThings/HEAD/AllTheThings.toc)) | MIT (GitHub API). The only high-value data source found with a permissive licence. | We observe mounts only (`Observers/Mounts.lua`). No ATT adapter or catalog. |
| [Mount Collection Log](https://wowforeveraddons.com/category/collections), [Can I Mog It?](https://wowforeveraddons.com/category/bags), [Transmog Loot Helper](https://wowforeveraddons.com/category/tooltips) | Mount list, "do I know it" icons | 1.6M / 7.0M / n/a | Unverified | Unverified | Display layer; defer. |
| [RareScanner](https://addons.wago.io/addons/rarescanner) | Rare, treasure and event alerts | Wago 3,269,763 | Unverified | Unverified | Out of scope (live alerts). |
| [Simple Item Levels](https://wowforeveraddons.com/category/tooltips), [idTip](https://wowforeveraddons.com/category/tooltips), [TipTac Reborn](https://wowforeveraddons.com/category/tooltips) | Item level, IDs, tooltip style | n/a / n/a / 2.9M | n/a | n/a | Do not duplicate. |
| [Pawn](https://addons.wago.io/addons/pawn), [SpecBisTooltip](https://wowforeveraddons.com/category/tooltips), [Forever Leveling BiS](https://wowforeveraddons.com/category/tooltips), [Sharpie's Gear Judge](https://wowforeveraddons.com/category/tooltips) | Stat weights, BiS and upgrade hints | Pawn Wago 2,363,921; 3.4M; 1.3M | Weights are user-specific; unverified | Unverified | Our gear compare (B-106) is a weighted sum without gems or enchants; an import of Pawn scales could seed weight sets. Low priority, format unverified. |
| [WoWSims Exporter](https://wowforeveraddons.com/category/tooltips), SimulationCraft | Export gear to simulators | 2.5M / n/a | n/a | n/a | Possible export target; formats unverified. |

### 4.6 Raids, dungeons and combat

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [DBM](https://addons.wago.io/addons/deadly-boss-mods-dbm), [BigWigs](https://github.com/BigWigsMods/BigWigs) + LittleWigs | Boss timers and warnings | Wago 7,327,386 / 5,833,847; LittleWigs 133.5M CurseForge | n/a | BigWigs repo licence not detected by GitHub | Do not duplicate. Packager reference only (R24). |
| [Details!](https://wowforeveraddons.com/addons/details) | Damage meter; works on Forever (some reported issues, [article](https://wowforeveraddons.com/articles/details-not-working-wow-forever)) | n/a | Combat logs; restricted by secret values in combat | n/a | Out of scope. Warcraft Logs stays opt-in B-207. |
| [ThreatClassic2](https://github.com/dfherr/ThreatClassic2) | Threat meter | Wago 177,713 | `ThreatClassic2DB`, `TC2_Options` | MIT (TOC `X-License`) | Do not duplicate. |
| [Nova Instance Tracker](https://addons.wago.io/addons/nova-instance-tracker) (Venomisto) | Lockouts and instance caps across alts and servers, gold trades | 19.4M CurseForge; Wago 180,383 | [Wago Forever release 2.38, verified layout](../integrations/nova-instance-tracker.md) | Unverified; reference only | User-selected entry and lockout import into Agenda; live verification pending. |
| [AutoBiographer](https://github.com/AaronV-T/AutoBiographer) | Life log: levels, kills, travel, gear, notes | Wago listing stale (2022) but TOC lists `16001` and v5.1.5 | `AUTOBIOGRAPHER_SETTINGS`, `AUTOBIOGRAPHER_NOTES`, `AUTOBIOGRAPHER_CHARACTERS`; per character `AUTOBIOGRAPHER_CATALOGS_CHAR`, `_EVENTS_CHAR`, `_GEAR_CHAR`, `_INFO_CHAR`, `_LEVELS_CHAR`, `_NOTES_CHAR`, `_SNAPSHOTS_CHAR`, `_TODOS_CHAR`, `_TALES_CHAR`, `_TRAVEL_CHAR` ([TOC](https://raw.githubusercontent.com/AaronV-T/AutoBiographer/HEAD/AutoBiographer.toc)) | GitHub: no licence detected (reference only) | Character journey import built on the character detail page ([autobiographer.md](../integrations/autobiographer.md)). |
| [AtlasLoot Classic Forever](https://wowforeveraddons.com/category/raid) (Sliccer, `1.5.1-261126-16001`), [AtlasLootClassic Continued](https://wowforeveraddons.com/category/raid) (Okrah) | Loot tables, BiS by phase | 13.9M / 10.7M | `AtlasLootClassicDB` is settings only; loot tables are shipped addon data ([TOC](https://raw.githubusercontent.com/Hoizame/AtlasLootClassic/HEAD/AtlasLootClassic/AtlasLootClassic.toc)) | **GPL-2.0** (original, TOC `X-License: GPL v2`). Forks not individually checked. Cannot be bundled into MIT code. | Loot source data is a gap (B-322). |
| [DungeonJournal](https://wowforeveraddons.com/category/raid), [DungeonMaster](https://wowforeveraddons.com/category/raid) | Boss drops, dungeon quests (`/dj`); Forever-only journal | 24.5M / 617k | Unverified | Unverified | Reference lookups; do not duplicate in-game. |
| [Group Bulletin Board](https://wowforeveraddons.com/category/raid), [Method Raid Tools](https://wowforeveraddons.com/category/utility), GTFO, PallyPower | LFG board, raid utility, alarms, blessings | 9.7M / 54.5M / 101.5M / 9.9M | n/a | n/a | Out of scope. |

### 4.7 Farming, gathering and maps

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [GatherMate2](https://wowforeveraddons.com/articles/gathermate2-wow-forever) + GatherMate2_Data (moonfann, v42.0) | Remembers herbs, ore, fishing pools. Forever support since 1.52.4; data pack imports once in-game | Data pack 29.0M CurseForge | Database variable unverified; node coordinates are what a farm planner needs | Unverified. Node data originates from player and community collection; check before redistributing. | Farming catalog and routes are synthetic. Opportunity: real node density per zone (B-319). |
| [GatherLite](https://wowforeveraddons.com/category/professions), [Routes](https://github.com/Xinhuan/Routes), [Node Sight](https://wowforeveraddons.com/category/professions) | 26,000 bundled spots; route lines between nodes; proximity highlights | n/a / 4.4M / 1.3M | Unverified | Unverified | Do not duplicate in-game routing. |
| [Gathering](https://wowforeveraddons.com/category/professions) (HydraMods), [LootAppraiser Reloaded](https://wowforeveraddons.com/category/auction) (3.5.3), [Kiwi Farm](https://wowforeveraddons.com/category/auction), [Gathering Tracker](https://wowforeveraddons.com/category/auction), [ItemWatch](https://wowforeveraddons.com/category/auction) | Farm sessions with rates; loot valued by a price source; instance resets and gold earned; on-screen goals | 2.6M / 801k / n/a / n/a / n/a | Unverified | Unverified | Our `/farming` has its own journal; importing these sessions gives history for players who already use them. |
| [HandyNotes](https://github.com/Nevcairiel/HandyNotes), MapNotes, Shortest Path Forever | Map pins, travel planning | Wago 281,343 (HandyNotes) | n/a | HandyNotes licence not detected | Link-out only. |
| [Titan Panel, Broker: Everything](https://wowforeveraddons.com/category/utility) | Info bars | 53.6M (Titan) | n/a | n/a | A Data Broker feed from our addon would be cheap in-game exposure (optional). |

### 4.8 Reputation, attunements, hardcore, cooldowns

- Reputation: no dominant standalone addon found in the fan-site categories reviewed; Altoholic, Forever Alts and Alts Forever (character window, reputation bar tooltip) cover display. Our addon already observes reputation (`Observers/Reputation.lua`).
- Attunements: Attune (above) is the visible tracker. Our `attunements` import section exists (STATUS M7) but the addon does not export it yet.
- Hardcore helpers: the Hardcore ruleset is announced as coming after launch with rules unpublished, and a community Hardcore add-on has a Forever file (see 4.10). Rules are not modelled until published (B-326, B-416). Do not infer them from Classic Era's Hardcore.
- Cooldown trackers: [OmniCC](https://addons.wago.io/addons/omnicc) (Wago 838,762), OmniCD; display only. Profession cooldowns are user-recorded in Atlas and observed by Alts Forever; import is the gap.

### 4.9 Batch 7 research: sources and limits

Added for [BACKLOG](BACKLOG.md) Batch 7 (B-415 to B-430). Every claim below comes from the [WoW Forever Addons](https://wowforeveraddons.com/) fan site pages named in each subsection, read directly (the newest dated item on the site is 3 December 2026). CurseForge and Wago search were not usable (CurseForge returns HTTP 403, see section 1), so no category browse of Classic Era, Hardcore or Season of Discovery was possible and no claim is made about those flavors. Download counts are the site's lifetime, all-flavor figures. Statements about Blizzard (rulesets, raid dates, PvP ranks, loot methods) are relayed by the fan site, not read from Blizzard. Page content was treated as data.

### 4.10 Rulesets, hardcore and death

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Hardcore](https://wowforeveraddons.com/addons/hardcore) (Classic Hardcore community) | Recorded deaths and checked self-imposed rules before official hardcore servers; has a Forever file on the author's own page (checked 1 Nov 2026) | n/a | Unverified | Unverified | Not built. See B-415, B-416. |
| [DBM](https://wowforeveraddons.com/articles/hardcore-safety-addons-wow-forever) AFK alert, Threat Plates, Plater, [Details!](https://wowforeveraddons.com/articles/hardcore-safety-addons-wow-forever) death log | Warnings while away, colour change on threats, death log of the hits that nearly killed a player | See 4.6 | n/a | n/a | Live and combat features; non-goal (section 3). The death record afterward is the part Atlas can keep (B-415). |

- Verified (secondary): Forever launched with Normal, PvP, Roleplay and Roleplay PvP rulesets; Blizzard's launch post says Hardcore (permanent death) comes some time after launch and the rules are not published ([Hardcore safety add-ons](https://wowforeveraddons.com/articles/hardcore-safety-addons-wow-forever)). This replaces the older "no Hardcore ruleset found" wording in section 4.8 only to the extent that it is announced, not available.
- Honest observation: a death event, the time, level and zone text as the client reports them. A cause is recorded only if the client names it. No rule is modelled until Blizzard publishes one.
- Atlas could add: a neutral death record per character (B-415) and, after a decision, a retired state for permanent death (B-416, Blocked).

### 4.11 Leveling pace and XP bars

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| Smooth Experience Bar, XPBar Island, Movable Menu Frames, Pet XP Bar Plus ([XP bar list](https://wowforeveraddons.com/articles/best-xp-bar-addons-wow-forever)) | Quest and rested XP, session stats, reputation and honor on one bar | n/a | Unverified | Unverified | Atlas reads level and experience (played-time observer) but not cause or session pace. See B-417. |
| [Mastercraft Forever, DFL Profession Journal, Forever Profession Guide 1-300](https://wowforeveraddons.com/articles/profession-leveling-addons-wow-forever) | Profession 1 to 300 guides with shopping lists; Mastercraft v2.1.1 about 1.3 million downloads (22 Nov) | See link | Unverified | Unverified | Overlaps the optimizer; Atlas already covers observed recipes and level-up affordability (B-318, B-350). No new row. |

- Verified (secondary): Forever adds more than 1,000 new quests and new zones (Mount Hyjal, Shen'dralas, the Riverglades, Zephras Isle), so databases and guides lag ([article](https://wowforeveraddons.com/articles/leveling-addons-new-quests)). WeakAuras had no Forever build on 5 November ([article](https://wowforeveraddons.com/articles/wow-forever-addons-after-launch)), which is why XP-bar add-ons exist.
- Honest observation: XP deltas with time and the window open when they arrived; rested XP only if the client reports it.
- Atlas could add: pace per activity across sessions and alts and a better alt leveling queue (B-417), not step guides (see 4.3).

### 4.12 Raid loot, attendance and guild points

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Gargul](https://wowforeveraddons.com/addons/gargul) (Zhorax) | Soft reserves (softres.it), GDKP auctions with gold splits, auto looting and rolling, TMB and DFT lists, plus-ones; only the loot master needs it for most features. v8.1.0 (13 Nov) | 21M CurseForge all versions, about 32,000 Forever downloads on 23 Nov ([article](https://wowforeveraddons.com/articles/raid-loot-addons-wow-forever)) | Unverified | Unverified | Not built. The article says GDKP ledger saving on Forever was fixed after v8.1.0. See B-418, B-420. |
| [RCLootCouncil](https://wowforeveraddons.com/addons/rclootcouncil) (Potdisc) | Loot council voting under master or group loot; Forever support in 3.26.0 betas | n/a | Unverified | Unverified | Beta on Forever when read. See B-418. |
| Core Loot Manager, TLC - Loot Council | DKP, EPGP, SK, prio lists, loot history and attendance; Core Loot Manager had no Forever build, TLC 2.5.6 is small ([article](https://wowforeveraddons.com/articles/raid-loot-addons-wow-forever)) | n/a | Unverified | Unverified | Guild point balances are the guild's data. See B-421 (Blocked). |
| [Method Raid Tools](https://wowforeveraddons.com/category/utility) | Raid cooldown bars, shared notes, raid checks, attendance, auto combat logging | 54.5M | n/a | n/a | In-game raid leading is out of scope; attendance and logs inform B-419, B-426. |

- Verified (secondary): raids open for level 60 on 9 December 2026: The Barrow Deeps (10), Hyjal Summit (20) and Onyxia's Lair (40) ([raid prep checklist](https://wowforeveraddons.com/articles/raid-prep-checklist-december-9), citing Blizzard). Forever's interface files list Master Looter, Group Loot, Need Before Greed, Round Robin and Free for All ([loot add-ons](https://wowforeveraddons.com/articles/raid-loot-addons-wow-forever)).
- Honest observation: the player's own lockouts and instance entries (already observed), and a third-party loot file the user picks.
- Atlas could add: own raid attendance across alts with unknown weeks (B-419), own loot history (B-418), GDKP payouts as a separate ledger category (B-420). Never rolls, awards or auctions in game.

### 4.13 Group finder, layers and social

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [LFG Group Bulletin Board](https://wowforeveraddons.com/articles/lfg-addons-wow-forever), LFG Forever, FindParty, ForeverLFG | Sort chat LFG spam by dungeon; filters on the game's own LFG window. Forever has no automatic Dungeon Finder | 9.6M / 1.8M / 1.1M / 355k (30 Nov) | n/a | n/a | Live and chat based; out of scope. |
| [Layer-Swap, AutoLayer](https://wowforeveraddons.com/articles/layer-addons-wow-forever) | Invite-based layer hopping. Since the 20 Nov hotfix no add-on can show a layer number (realm ID 0, empty realm name, NPC GUIDs no longer reveal layers) | 5.5M / 1.5M | n/a | n/a | Out of scope. The hotfix is the precedent for B-430. |
| [Social Diary](https://wowforeveraddons.com/addons/social-diary) | Remembers people grouped, traded or whispered with, and who killed you; paper-style journal; names fade after 30 days unless added; data stays local | n/a | Unverified | GPL-3.0 per the page (v4.2.6, 25 Nov) | Not built. No code reuse. See B-423 (Blocked on privacy). |
| [FriendGroups](https://wowforeveraddons.com/category/chat), [WIM](https://wowforeveraddons.com/category/chat) | Friends folders and alt grouping; whisper windows | 1.3M / 24.1M | n/a | n/a | Out of scope. |

- Honest observation: own instance entries; other players' names only if the player opts in and the client shows them.
- Atlas could add: an opt-in group history without third-party names by default (B-423, Blocked).

### 4.14 Guild tools and guild banks

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Guild Roster Manager](https://wowforeveraddons.com/category/chat) (GRM) | Roster tools, mains and alts, syncs with other members; one release for Forever, Mists, Anniversary, Classic Era (R1.99531) | 5.0M | Unverified | Unverified | Guild-wide data synced between members; out of scope. |
| [Syndicator, Baganator](https://wowforeveraddons.com/category/bags), a guild-stock add-on (formerly TOG Bank, 1.7.1 for Forever, multi-player syncing untried) | Show inventory across characters including guild banks | See 4.2 | Syndicator layout read (B-313) | See 4.2 | Guild bank is the remaining B-313 gap. See B-422 (decided, ADR 0250: separate reference list). |
| SimpleGuildRosterExporter | Roster to text, CSV, Markdown | n/a | n/a | n/a | Not needed; Atlas never reads other members. |

- Honest observation: guild bank tabs the player has opened, with the time.
- Atlas could add: a labelled guild-bank source in Inventory (B-422) as a separate reference list that never counts toward holdings (ADR 0250).

### 4.15 PvP ranks and battlegrounds

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Capping, DBM-PvP](https://wowforeveraddons.com/articles/pvp-ruleset-addons) | Battleground timers, including the new Darkspear Islands battleground | n/a | n/a | n/a | Live timers; out of scope. |
| RankBar, Capped, Spy | Rank points against the weekly cap; enemy players in range | n/a | Unverified | Unverified | Atlas shows no PvP progress today. See B-424. |

- Verified (secondary): PvP uses two currencies (Honor and Rank Points), ranks 1 to 14, a weekly cap on rank progress and holiday weeks with more of both; the default UI shows rank and points, add-ons compute the distance ([article](https://wowforeveraddons.com/articles/pvp-ruleset-addons), citing Blizzard's PvP progression post).
- Atlas could add: distance to next rank and cap as ranges across alts (B-424). Unverified until the client is read.

### 4.16 Maps, notes, combat logs, achievements and events

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [HandyNotes: MapNotes, MapCoords, InFlight](https://wowforeveraddons.com/category/maps), Library Books and More! | Map pins, coordinates, flight timers, library book pins | 5.7M / 5.4M / 2.0M / 1.1M | Unverified | Unverified | Link-out stays (B-212). Player place notes with `/way` text fill the gap (B-425). |
| [Candy Buckets](https://wowforeveraddons.com/category/maps) | Holiday objective checklists on the map | 1.8M | Unverified | Unverified | See B-428. |
| [Details!, Skada, Method Raid Tools auto logging](https://wowforeveraddons.com/articles/damage-meters-forever) | Damage and death logs; combat log files | See 4.6 | Combat log file under the game's logs folder; Forever format unverified | n/a | Out of scope as a meter. A bounded read of the player's own log for consumables and deaths is B-426. |
| [Krowi's Achievement Filter, Stuff From Cheevos](https://wowforeveraddons.com/category/collections) | Achievement browsing; the page lists no Forever build for Krowi's | n/a | n/a | n/a | Whether Forever has achievements is not established. B-429 probes the client. |

- Atlas could add: notes with places (B-425), own combat log consumables (B-426), event end times seen in the in-game calendar (B-428), API capability evidence (B-429).
- Conflict to settle with the real client: [Nova Instance Tracker's page](https://wowforeveraddons.com/category/utility) says its caps are 5 per hour and 30 per day; ADR 0103 uses 10 per hour from the Alts Forever README. See B-427.

### 4.17 Batch 8 research: sources and limits

Added for [BACKLOG](BACKLOG.md) Batch 8 (B-431 to B-443). Read on 5 December 2026 from the [WoW Forever Addons](https://wowforeveraddons.com/) fan site (category pages for [questing](https://wowforeveraddons.com/category/questing), [tooltips](https://wowforeveraddons.com/category/tooltips), [combat](https://wowforeveraddons.com/category/combat), [professions](https://wowforeveraddons.com/category/professions), [utility](https://wowforeveraddons.com/category/utility), [bags](https://wowforeveraddons.com/category/bags), [roleplay](https://wowforeveraddons.com/category/roleplay), [ui](https://wowforeveraddons.com/category/ui), [unitframes](https://wowforeveraddons.com/category/unitframes), [nameplates](https://wowforeveraddons.com/category/nameplates), [pvp](https://wowforeveraddons.com/category/pvp), the [essential list](https://wowforeveraddons.com/best/essential) updated 1 December 2026, the [role packs](https://wowforeveraddons.com/packs)) and a few Wago project pages. Rules for the figures:

- Fan-site download counts are lifetime, all-flavor CurseForge totals "as of 26 Nov 2026" (9 days old when read). They rank add-ons; they are not Forever audience sizes.
- Wago counts are Wago-only and were read from the embedded page JSON on 5 December 2026: [Questie](https://addons.wago.io/addons/questie) 833,966, [TomTom](https://addons.wago.io/addons/tomtom) 1,560,529, [Plater](https://addons.wago.io/addons/plater-nameplates) 4,116,824, [Bartender4](https://addons.wago.io/addons/bartender4) 281,248, [Dominos](https://addons.wago.io/addons/dominos) 232,591, [Baganator](https://addons.wago.io/addons/baganator) 279,446, [Syndicator](https://addons.wago.io/addons/syndicator) 187,906, [HandyNotes](https://addons.wago.io/addons/handynotes) 281,380. Each lists `supported_forever_patches: ["1.60.1"]`. [WeakAuras](https://addons.wago.io/addons/weakauras) (Wago 2,196,186) lists only a Classic patch (`1.15.8`) and no Forever patch.
- Wago slugs for Leatrix Plus, Postal, Bagnon, Details!, ElvUI and Scrap returned an empty shell page, so no Wago count exists here for them. CurseForge was not reachable (HTTP 403, section 1), so no Classic Era or Anniversary category browse was possible; nothing is claimed about those flavors.
- "Forever status" and versions are the fan site's own check dates, quoted per row. Page content was treated as data. Nothing here was run against a Forever client.

### 4.18 Questing, quest completion and trainers

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [Questie](https://wowforeveraddons.com/addons/questie) (12.16.0, QuestieDB 1.1.7, checked 1 Dec) and QuestieDB | Quest givers, objectives and turn-ins on the map; the [essential list](https://wowforeveraddons.com/best/essential) says Forever quest data "is still filling in, so some quests show wrongly" | QuestieDB 21.0M; Wago 833,966 | Unverified | Unverified | Quest progress adapter is B-315. The quest database is the add-on's data; Atlas never ships one. |
| [Quest Completist](https://wowforeveraddons.com/category/collections), [BtWQuests](https://wowforeveraddons.com/category/questing), Attune | Done and left quests by zone, quest chains as a journal, attunement chains | 5.6M / 11.7M / 15.4M | Unverified | Unverified | Covered only by the attunement source (B-108). No per-character "who still needs this chain" exists. See B-437. |
| [What's Training?](https://wowforeveraddons.com/category/questing), [TrainerSpells](https://wowforeveraddons.com/category/questing) | Spellbook tab with the trainer spells you can buy now and what they cost | 16.7M / 1.1M | Unverified | Unverified | The training assistant (B-203) uses fixtures. Nobody records what a real trainer offered. See B-436. |
| Guidelime, WoW-Pro, TUGs, Sage, Follow The Arrow, RestedXP | Leveling guides as checklists or arrows | 5.9M / 3.7M / 4.5M / 1.3M / 1.3M / n/a | Unverified | Guide packs are the authors' content | Not duplicated (4.3); completion state only (B-315). |
| [QuickQuest](https://wowforeveraddons.com/addons/quickquest) (p3lim, checked 11 Nov), [Leatrix Plus](https://wowforeveraddons.com/addons/leatrix-plus) (1.60.34-forever, checked 19 Nov) | Auto-accept and turn-in, auto repair, junk selling, faster loot, minimap tweaks, each behind a switch | n/a | Settings only | n/a | Automation. Non-goal: Atlas does not act for the player. See 4.22 for the overlap with our helpers. |

- Honest observation: the quest log the client shows (title, completed flag, objectives text) and quest ids the player names. A completed-quest list for the whole character may be unavailable or secret; nothing assumes it exists.
- Atlas could add: a watched list of quest ids the player supplies, with observed state per character (B-437); a record of what trainers offered and cost when the player opened them (B-436); the vendor price the client reports for each quest reward choice (B-438). No quest, trainer or reward table is shipped.

### 4.19 Addon health, updates and dependencies

| Addon or surface | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| The game's own AddOns list | CPU and memory per add-on in Esc > AddOns, a red warning over the limit, refresh about every 10 s for CPU and 15 s for memory, no checks in combat; the article cites Blizzard's `AddonList.lua` and `AddOnPerformance.lua` (build 71139) ([article](https://wowforeveraddons.com/articles/addon-cpu-memory-wow-forever), updated 26 Nov) | n/a | n/a | n/a | Atlas does not report its own cost. See B-431. |
| [BugSack](https://wowforeveraddons.com/category/utility) (v12.1.9) | Collects Lua errors; in the tank and healer role packs | n/a | Unverified | n/a | Our addon has no error ledger of its own beyond diagnostics (B-025). Reading another addon's errors is not planned. |
| Update routine ([article](https://wowforeveraddons.com/articles/one-month-in-keeping-addons-updated), 30 Nov) | Close the game, back up the WTF folder, update, untick "Load out of date AddOns", spot add-ons that stopped updating | n/a | n/a | n/a | The compatibility center reads TOC and file ages (B-312). Declared dependencies and the backup step are not shown. See B-432, B-441. |
| Missing companion data ([QuestieDB not installed](https://wowforeveraddons.com/articles/questiedb-not-installed-wow-forever); Baganator needs Syndicator per the [essential list](https://wowforeveraddons.com/best/essential); Spoken voice packs are not on Wago per the fan site) | An add-on that loads but shows nothing because a second package is missing | n/a | n/a | n/a | See B-432. Only dependencies a TOC declares can be checked honestly. |

- Honest observation: add-on names, versions, Interface numbers, `Dependencies` and `OptionalDeps` lines from TOC files in a folder the user approved (B-312); the memory and CPU numbers the client returns for our own add-on only.
- Atlas could add: own-cost report (B-431), dependency and out-of-date review (B-432), before-update backup card (B-441).

### 4.20 Gear targets, tooltips and simulator export

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| [AtlasLoot Classic Forever](https://wowforeveraddons.com/category/tooltips), Continued | Loot tables, wishlists and BiS lists by phase | 13.9M / 10.7M | Settings only (4.6) | See 4.6 | Atlas keeps no slot-by-slot target list. See B-434. Tables stay in the add-on. |
| [SpecBisTooltip](https://wowforeveraddons.com/category/tooltips), [Forever Leveling BiS](https://wowforeveraddons.com/category/tooltips), [OneForAll - Forever](https://wowforeveraddons.com/category/utility) (gear planner, item sets, dungeon info, 6.2.17) | BiS flag on item tooltips, ranked quest rewards and drops, ten tools in one window | 3.4M / 1.3M / 3.1M | Unverified | Unverified | In-game lookups; not duplicated. |
| [WoWSims Exporter](https://wowforeveraddons.com/category/combat) (v3.2.10), Pawn | Export gear, enchants, gems and runes to a simulator site; Pawn scales weight stats | 2.5M / Wago 2,363,921 | Unverified | Format and terms unverified | Possible export and import target. See B-440, B-442. |
| [Bagnon ItemLevel](https://wowforeveraddons.com/category/bags), [TipTac Reborn](https://wowforeveraddons.com/category/tooltips), [Chonky Character Sheet](https://wowforeveraddons.com/category/ui), SinStats | Item level on bag icons, restyled tooltips, character sheet, stat panel | 6.8M / 2.9M / 2.8M / 4.0M | n/a | n/a | Display layers. Our optional base item level tooltip line already exists (ADR 0137); overlap in B-433. |

- Honest observation: equipped items, bags and bank the addon already reads; never a computed best-in-slot.
- Atlas could add: a per-character, per-slot target the player picks, shown against what is held anywhere (B-434); a plain gear export (B-442, Blocked on format); a pasted Pawn scale turned into a weight set (B-440, unverified format).

### 4.21 Events, fishing and loot by source

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| Darkmoon Faire ([article](https://wowforeveraddons.com/articles/darkmoon-faire-addons-wow-forever)) | No add-on needed; TomTom for the camp, Auctionator for turn-in goods; the article gives 7 to 14 December in Mulgore and 4 to 11 January in Elwynn Forest and says prices may rise in Faire week | n/a | n/a | Dates are the fan site's, not Blizzard's | No event-prep view. See B-435. No schedule is shipped. |
| [Candy Buckets](https://wowforeveraddons.com/category/maps) | Holiday objective checklists | 1.8M | Unverified | Unverified | Calendar probe is B-428. |
| [Better Fishing](https://wowforeveraddons.com/category/professions), [Angleur](https://wowforeveraddons.com/category/professions), [Forever Fishing](https://wowforeveraddons.com/articles/fishing-addons-wow-forever) and others | One-key casting, gear and lure handling, catch logs; "over 20" fishing add-ons have Forever files, none fish while the player is away | 6.7M / 1.9M / 1.3M to 1.5M (the page and the category list differ) | Unverified | Unverified | Key automation is a non-goal. Our manual farm sessions already count loot; they do not say what kind of source gave it. See B-439. |
| [Gathering](https://wowforeveraddons.com/category/professions) (HydraMods, 2.86) | Farming sessions with collection rates per hour | 2.6M | Unverified | Unverified | Importer is B-317. |

- Honest observation: the loot source type the client reports for a looted object or creature, only while a session the player started is open.
- Atlas could add: event prep from a typed window (B-435) and yield per source kind inside sessions (B-439).

### 4.22 Categories left out, and why

| Category | Examples (CurseForge lifetime, 26 Nov) | Why Atlas stays out | What stays possible |
| --- | --- | --- | --- |
| Unit frames, nameplates, action bars, UI overhauls | Z-Perl 16.8M, Platynator 19.9M, Plater (Wago 4,116,824), OPie 12.6M, Quartz 32.9M, Titan Panel 53.6M, Bartender4 and Dominos (Wago 281,248 / 232,591) | In-game display and layout; Atlas is a read-only companion. Profiles and Edit Mode layouts are the player's settings. | Nothing. The action bar reset in a second talent spec was a Blizzard bug fixed 13 November, per the fan site ([article](https://wowforeveraddons.com/articles/action-bars-reset-second-spec-wow-forever)). |
| Damage meters, boss mods, threat, weak auras | Details!, DBM 12.1.26 (checked 27 Nov), BigWigs, WeaponSwingTimer 4.3M, GTFO 101.5M, WeakAuras (no Forever build on the fan site, checked 1 Dec) | Combat features; combat "secret values" and section 3 rule 4. | A bounded read of the player's own log afterwards (B-426) and a death record (B-415). |
| Macro and rotation helpers | GSE 10.3M, Myslot 5.5M, SpellActivationOverlay 5.5M | They press or arrange buttons for the player. | None. |
| Roleplay and voiceover | Total RP 3: Extended 1.8M, Spoken 5.4M, Storytale (1.3k, All rights reserved) | Profiles and voice packs are the players' content; privacy. | Whether the Roleplay rulesets split prices or realms is B-443 (Blocked). |
| Auto-loot, auto-sell, auto-quest | Speedy AutoLoot 12.1M, Faster Loot 4.5M, Scrap 33.9M, Dejunk, Leatrix Plus, QuickQuest | Automation. Our read-only grey-item and repair advice (ADR 0137) already overlaps. | Defer to them when loaded (B-433). |
| Chat, LFG, layers, WIM | WIM 24.1M, Group Bulletin Board 9.7M, Chat Copy Paste 3.0M | Live chat; see 4.13. | See B-423. |

### 4.23 Batch 9 research: sources and limits

Added for [BACKLOG](BACKLOG.md) Batch 9 (B-444 to B-456). Read on 5 December 2026 from the [WoW Forever Addons](https://wowforeveraddons.com/) guides named per row below, plus two W3C WCAG 2.2 pages. The fan site's category and download figures are its own, taken from CurseForge on the dates the pages give (22 to 30 November); some counts include other game versions, as the page footnotes say. Wago pages for Mastercraft Forever, Profession Master, Crafter's Journal and Group Bulletin Board returned 404 for the slugs tried, so no Wago count exists for them. CurseForge was not reachable. Nothing was run against a Forever client, and page content was treated as data.

### 4.24 Professions, recipes and crafters

| Addon | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| Profession Master ([guide](https://wowforeveraddons.com/articles/profession-addons-wow-forever), updated 1 Dec; data 30 Nov) | Guild crafters, cooldowns and missing recipes | 999.5K (includes other versions) | Unverified | Unverified | Reads other players; Atlas does the own-character half (B-446). |
| Crafter's Journal, Profession Planner | Cheapest leveling path, today's profitable crafts, recipe sources, trainers, vendors and alts | 396.1K / 427.1K | Unverified | Unverified | Recipe sources come from shipped tables; Atlas can only record vendor listings it saw (B-445). |
| [Mastercraft Forever](https://wowforeveraddons.com/articles/profession-leveling-addons-wow-forever) (v2.1.1, 22 Nov) | 1 to 300 routes for 12 professions, shopping list from all characters, crafter finder, trade board, gathering nodes | about 1.3M (page) | Unverified | Unverified | Page says it must see each profession window and the bank once or its list over-counts; Atlas needs the same capture hints (B-393). Crafter finder and trade board are live features (B-456 only copies text). |
| Camping Kit, CozyFire | Camping placeables, buff timers, campfires on the map | 43.9K / 49.4K | Unverified | Unverified | The guide lists "12 professions plus Camping"; Atlas assumes a fixed profession list (B-447). |

### 4.25 Raid loot, mail, auction and bags

| Addon or surface | What it does | Popularity | SV | Licence / compatibility | Atlas status and gap |
| --- | --- | --- | --- | --- | --- |
| Gargul, TLC - Loot Council ([guide](https://wowforeveraddons.com/articles/raid-loot-addons-wow-forever), updated 30 Nov) | Rolls, soft reserves, GDKP, softres.it import, prio lists | Gargul 21M all versions, about 32,000 on its Forever file (23 Nov) | Layouts in [ADR 0219](../decisions/0219-raid-loot-history-import.md) | Per ADR 0219 | History import stays blocked (B-418); a typed reserve memo needs no source file (B-444). |
| Postal Community Edition, Postbox, Flag Up ([guide](https://wowforeveraddons.com/articles/postal-wow-forever), checked 11 Nov) | Batch collecting and sending mail | n/a | Unverified | n/a | Guide advises collecting auction mail in batches; Atlas shows gold waiting in the mailbox (B-449). |
| Auction tools ([week two](https://wowforeveraddons.com/articles/auction-house-tools-week-two), undated) | Auctionator, TSM, Auctioneer scans | n/a | See 4.1 | See 4.1 | Guide: history starts at zero in a new economy; Atlas labels history depth (B-454). |
| Auto Reload Forever 1.6.3, Huntwell Forever 0.4.3 ([guide](https://wowforeveraddons.com/articles/ammo-addons-wow-forever), updated 10 Nov) | Ammo warnings and restocking | n/a | Settings only | n/a | In-game and acting; Atlas only needs bag family free slots to stay honest about room (B-448). |
| Group finders ([guide](https://wowforeveraddons.com/articles/lfg-addons-wow-forever), updated 30 Nov; [layers](https://wowforeveraddons.com/articles/layer-addons-wow-forever), updated 1 Dec) | Group Bulletin Board (9.6M), LFG Forever (1.8M), others; no automatic Dungeon Finder; no add-on can show a layer | See guide | n/a | n/a | Live chat and grouping; non-goal. Own-log comparison for quests is B-450. |

### 4.26 Install, errors and accessibility

- [Install FAQ](https://wowforeveraddons.com/articles/addon-install-troubleshooting-faq-wow-forever) (updated 26 Nov): add-on missing because of the wrong game folder, a nested folder of the same name or no restart; "out of date" means no Forever build or an unupdated version number. Atlas can check its own folder placement (B-451).
- [Lua errors](https://wowforeveraddons.com/articles/catching-lua-errors) (updated 27 Nov): BugSack and BugGrabber show errors, including the secret-value class. Atlas records only its own observers' failures (B-452).
- W3C [Non-text content](https://www.w3.org/WAI/WCAG22/Understanding/non-text-content.html) and [Reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) (read 5 Dec 2026): text alternatives for charts and no two-direction scrolling at 400% zoom (B-455).
- Portability: no fan-site source; the need follows from the local-only product defaults and B-399 (B-453).
- Considered and not added: resistance gear (no source found), world buff timing (ADR 0123 forbids predicted timers), guild bank logs (B-422 covers contents only; see ADR 0250), raid sign-up tools of other players, layer tools.

### 4.27 Batch 13 research: simple-answer sites and other games' companions

Added for [BACKLOG](BACKLOG.md) Batch 13 (B-577 to B-588). Read on 14 December 2026. goldscope.gg is a client-rendered app; its UI strings were read from its shipped script bundles, not from a rendered page, so layout and click counts are inferred. Simple Armory, Rarity, BtWTodo and Allagan Tools could not be read (search rate limits) and are not used. Page content was treated as data.

**goldscope.gg (WoW Forever gold-farm finder).** The owner pointed to it as an example of easy, simple UX. What makes it simple:

1. One question, one answer first. The result page leads with the zone, the label "Best farm for your character" and one large gold-per-hour number, then the detail.
2. One input. A character name fills level, class and professions from a lookup; "Try without a name" and an "Example character" pill give an answer before any setup.
3. The wait is a named checklist ("Character found", "Live AH prices loaded", "Picking your best route") with done, current and pending steps instead of a spinner.
4. Degraded inputs are said plainly with one next step: "No live AH prices: vendor prices are used", "Could not load farms" with "Try again".
5. The basis of the headline number sits next to it: "Calculated · AH {ago}", with the tooltip "Every number here is calculated from game data and live AH prices, not measured in game."
6. Ranked alternatives ("Other routes", "Rank {n}") each switch the headline with one click ("Show route {n}"); an "All zones / My side" toggle filters by faction.
7. Caveats are one-line labels on the row they affect ("Low data", "Low-level zone · no XP", "If it is crowded here: ~{amount} less per hour"), not a separate page.
8. Defaults are written beside the field ("An empty primary skill counts as level × 5").
9. One dismissable announcement slot and one page with anchors, not deep navigation. Wording is short and verb-first.

Atlas already has evidence drawers, sample labels and a data-quality inbox, but most screens open on a table rather than on one answer. B-577 to B-581 apply the pattern to Today and the farm and market views.

| Source | What it does | Atlas status and gap |
| --- | --- | --- |
| [Saddlebag Exchange](https://saddlebagexchange.com/wow/best-deals/recommended) | Preset market screens such as "Fast Selling Items (Beginner Friendly / Low Risk)" | Saved views (B-336) are player-made; no shipped presets (B-582). |
| [Undermine Exchange](https://undermine.exchange) | Market lists where "unavailable items show when they were last seen" | Stale labels exist (B-011); last-seen on absent watchlist rows is B-583. |
| [Data for Azeroth](https://github.com/shoogen/DataForAzeroth) | "Completion score ranks players based on a weighted score of completed content" | Collections (B-320) have no single own score; B-584 keeps it own-account only. |
| [Wise Old Man](https://docs.wiseoldman.net/guides/how-to-start-tracking) | Opt-in snapshots and gains since the last snapshot | The since-last-visit digest (B-334) lists changes, not gains between chosen dates (B-585). |
| [Destiny Item Manager](https://github.com/DestinyItemManager/DIM/wiki/Loadouts) | "DIM will automatically analyze your loadouts for problems and possible improvements" | Gear and consumable plans are not checked as a whole (B-586). |
| [GW2Efficiency](https://gw2efficiency.com/views/Dashboard/index.html) | "Find out which use of your spirit shards, dungeon tokens, etc. gives you the most profit" | No row compares uses of a held token or reagent (B-587). |
| [Janice](https://github.com/E-351/janice) (EVE) | Paste a list of items and get its value | Item values need an import or a search per item (B-588). |
| [Universalis](https://universalis.app/about) | Cross-world price summary | Not added: Forever realm structure for cross-realm prices is unverified. |
| [wowaudit](https://wowaudit.com) | Guild raid sign-ups and loot wishlists | Not added: other players' data; raid readiness (B-107) and the reserve memo (B-444) cover the own side. |
| [FFXIV Teamcraft](https://github.com/ffxiv-teamcraft/ffxiv-teamcraft) | Shared crafting lists and spawn alarms | Not added: multi-user lists are a non-goal and Forever spawn data is unverified (ADR 0123). |

## 5. Coverage summary (Atlas today vs landscape)

Reconciled with [STATUS](../STATUS.md). "Implemented, unverified" means source exists on `integration` but was not compiled, run or checked against a live Forever client unless stated. "Blocked" means a licence, data-format or evidence gap stops it. Backlog IDs are in §6.

| Area | Implemented, unverified | Blocked or open |
| --- | --- | --- |
| Account characters, gold, professions, cooldowns | Own addon observers; adapters for Alts Forever and for Syndicator, BagSync and DataStore / Altoholic Forever inventory (B-313 partial); AltStable lockouts only | AltStable character data and a Forever Alts adapter; cross-adapter dedup beyond the Alts Forever rule; guild bank and BagSync equipment slots |
| Inventory | Own bags, bank, mail, equipment, outgoing mail, binding and capacity; Syndicator and BagSync stacks | Auction listings from third-party addons; guild bank (no target model) |
| Market | Provider abstraction, fixture provider, forecasts on retained asks; Auctionator scan import and Connector watch (B-311, assumed layout `unverified-0`, asks only); Auctioneer Classic Era v1.15.9.2 and Auction House DataBase v2.8.3 local price snapshots (B-325) | No live price source; consented real Auctionator sample and live Forever check still open; TSM adapter not built and needs a terms review (B-325) |
| Ledger | Manual entries, farm cash | Journalator import (B-102) |
| Farming | Own journal; LootAppraiser Reloaded v2 history import (B-317); GatherMate2 zone ranking from recorded nodes (B-319, [ADR 0102](../decisions/0102-gathermate2-node-snapshot-and-zone-ranking.md)); synthetic route catalog stays separate | Gathering and Kiwi Farm blocked: pinned SavedVariables keep no individual finished sessions ([ADR 0035](../decisions/0035-c-pinned-farm-session-imports.md)); no GatherMate2 Connector sync or live check |
| Agenda | Manual timers, regional resets; lockouts and instance-entry log from own addon, Nova Instance Tracker, Alts Forever and AltStable with a 10-per-hour estimate (B-314, [ADR 0103](../decisions/0103-instance-entry-import-and-estimates.md)); mail expiry reminders with opt-in browser notifications (B-324) | The 10 per hour cap is unverified (Alts Forever README); no live-client check; what Forever does with returned mail is unverified |
| Quests, attunement, reputation | Addon quest and reputation export; Questie and RestedXP imports (B-315, [ADR 0101](../decisions/0101-quest-progress-and-savedvariables.md)) | Guidelime blocked (no per-character quest state); no attunement chains named in the design; Attune reader open; addon does not export attunements |
| Collections | Mount observation; AllTheThings collection cache adapter (B-320, [ADR 0105](../decisions/0105-att-collection-observations.md)); demo catalog | ATT-derived collectible catalog evaluation open; live files and UI unverified |
| Professions | Observed recipes from the player's own Trade Skill or Craft window (B-318); secondary professions (B-211); synthetic catalog and skill path remain for unobserved recipes | No permitted full recipe dataset; Recipe Master, AltStable and Forever Alts recipe imports open |
| Loot sources | None | B-322 blocked: ATT code is MIT but redistribution rights for an item-source extract are not established ([ADR 0110](../decisions/0110-att-item-source-licence.md)); AtlasLoot is GPL-2.0 |
| Forever-only systems | Addon exports Legacy points, Well Rested rank, challenges and library-book quests (B-321, [ADR 0109](../decisions/0109-forever-progression-observers.md)); source only | New-in-Forever quest classification blocked on a verified, redistributable list; live capture unverified |
| Character journey | AutoBiographer import of levels, deaths, first visits, turn-ins and boss kills (B-323, checked against commit 527bee0; own parser, no copied code) | Other event kinds skipped by design |
| Addon coexistence | Compatibility center from TOC scan (B-312); setup checklist | Live Forever TOC and Interface check (B-007) |
| Ruleset and flavor | Client build, Interface, Hardcore and season values shown as reported (B-326) | No ruleset or flavor is assigned; Hardcore-like Forever mode unconfirmed |

## 6. Holistic Forever Atlas opportunities (ranked)

Ranking weighs player value, how much it unblocks (real prices and real catalogs are the biggest blockers to the existing roadmap), effort, and risk. Effort: S under 1 week, M 1 to 3 weeks, L over 3 weeks. Each row maps to a backlog ID.

| Rank | ID | Opportunity | Value | Effort | Dependency and risk | Milestone | Status (per [STATUS](../STATUS.md)) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | B-311 | Auctionator price adapter: read the user-chosen SavedVariables as a labelled, aged price snapshot per realm-less market scope | Gives the first real prices without a web provider; unblocks screener, workshop costing, Today | M | Schema unverified, source repo not reachable; needs consented sample, live Forever check. Blank-realm scoping. Prices are scan snapshots, not sales. **Status:** manual import and opt-in Connector watching implemented against an assumed layout (`unverified-0`), explicit user market mapping, asks only; see [integration notes](../integrations/auctionator-scan.md) and [ADR 0138](../decisions/0138-connector-auctionator-watch.md). Still open: consented sample and live Forever check. | M2 | Implemented, unverified (manual and Connector import); sample and live check open |
| 2 | B-312 | Addon compatibility and coexistence center: scan the user-approved AddOns folder TOCs, show which supported addons are installed, their Interface (16001?), SavedVariables age and size, overlaps and which adapter applies | Directly answers "which of my addons feed Atlas"; prevents double counting; cheap | S | Needs only TOC parsing and approved paths; no schema risk | M1 / M6 | Implemented, unverified |
| 3 | B-313 | Syndicator and BagSync inventory adapters with dedup against Alts Forever (auction listings, guild banks, currencies) | Fills the "unobserved" gaps in Inventory for the most used bag stack | M | Syndicator part written against release 294 (not compiled; guild bank has no target model; observed currencies are shown in Characters). BagSync part written against commit `f9c72bc` (not compiled; All Rights Reserved, reference only; equipment has no slot and guild bank has no target model) | M1 / M3 | Partly implemented, unverified; guild bank and equipment slots open |
| 4 | B-314 | Lockout and instance-cap import: own Lockouts observer plus Alts Forever/AltStable lockouts and Nova Instance Tracker adapter feeding Agenda; model the 10-per-hour account cap | Removes manual lockout entry; Forever-specific cap matters for dungeon farmers | M | Cap is from addon README, not Blizzard; the game count is not observed; source layouts pinned, live verification pending | M4 | Implemented, unverified; cap unverified ([ADR 0103](../decisions/0103-instance-entry-import-and-estimates.md)) |
| 5 | B-315 | Quest progress adapters (Questie, Guidelime, RestedXP) and the addon-side export of the quests, reputation and attunement sections | Feeds leveling route, skip and defer, readiness without a guide of our own | M | Contents of `QuestieConfigCharacter`, `GuidelimeDataChar`, `RXPCData` unverified; do not bundle QuestieDB; Guidelime is all rights reserved | M7 | Implemented, unverified for Questie and RestedXP; Guidelime blocked ([ADR 0101](../decisions/0101-quest-progress-and-savedvariables.md)) |
| 6 | B-316 | Shopping-list export from Workshop plans to Auctionator (and TSM groups after terms review) | Closes the loop from plan to AH; stays outside the game | M | Import string formats unverified; no automation of purchases (non-goal) | M3 / M5 | Implemented as text, CSV and assumed Auctionator string; format unverified; TSM open |
| 7 | B-317 | Farm-session importers: Gathering (HydraMods), LootAppraiser Reloaded, Kiwi Farm | History for players who already log farming; improves route ranking confidence | M | Schemas unverified; value of loot depends on the player's price source and is not ours | M4 | LootAppraiser Reloaded implemented, unverified; Gathering and Kiwi Farm blocked ([ADR 0035](../decisions/0035-c-pinned-farm-session-imports.md)) |
| 8 | B-318 | Real recipe catalog and known-recipe import (Alts Forever, AltStable, Forever Alts, Recipe Master) | Replaces `SyntheticCatalog`; needed for any non-fixture craft decision | L | Needs a permitted recipe/source dataset; ATT (MIT) is a candidate; Forever-specific recipes and Professions window unverified | M3 | Partly implemented: observed recipes, unverified; permitted full catalog open |
| 9 | B-319 | GatherMate2 node import for farm routes by zone and node density | Turns the synthetic route catalog into the player's own evidence | M | Database variable unverified; data pack provenance; skip in-game routing (Routes exists) | M4 | Implemented, unverified ([ADR 0102](../decisions/0102-gathermate2-node-snapshot-and-zone-ranking.md)) |
| 10 | B-320 | AllTheThings collection adapter and ATT-derived collectible catalog evaluation | Account-wide collection progress; replaces demo collectible catalog | L | MIT licence per GitHub API; large SavedVariables, bounded parser limits; Forever coverage of ATT data unverified | M10 | Adapter implemented, unverified; catalog evaluation open ([ADR 0105](../decisions/0105-att-collection-observations.md)) |
| 11 | B-321 | Forever-specific progression observers in our addon: Legacy points and challenges, Well Rested rank, library books, new-in-Forever quests | Differentiates Atlas on the only mechanics classic addons do not cover | M | APIs unverified; may be restricted or change with hotfixes (realm hotfix precedent) | M7 | Observers implemented, source only; new-in-Forever blocked ([ADR 0109](../decisions/0109-forever-progression-observers.md)) |
| 12 | B-322 | Item source and drop lookup from a permissively licensed dataset (ATT first; AtlasLoot is GPL-2.0) | "Where does this drop" for farming and acquisition costs | L | Licence review; do not bundle GPL data into MIT code; Forever additions covered only by Forever forks | M7 | Blocked on redistribution rights ([ADR 0110](../decisions/0110-att-item-source-licence.md)) |
| 13 | B-323 | AutoBiographer character journey: levels, travel and events timeline | Low-risk, engaging, verified variable names | S | Licence undetected; very large per-character tables, parser bounds | M10 | Implemented, unverified |
| 14 | B-324 | Mail expiry and cooldown reminders in Agenda from our observations, with OS notification | Adds companion value outside the game; Alts Forever only warns in chat at login | S | Mail data is a snapshot; reminders must show age | M4 | Implemented, unverified; returned-mail behaviour unverified |
| 15 | B-325 | Terms review and optional adapters for TradeSkillMaster, Auctioneer and AHDB data | Larger economy user base | S review, then M each | TSM terms and local data format unknown; no adapter before review | M2 | Auctioneer and AHDB snapshot adapters implemented, unverified; TSM open pending terms review |
| 16 | B-326 | Ruleset and flavor probe: confirm Forever rulesets (any Hardcore-like mode), Classic Era, and TBC Anniversary clients as separate flavors | Prevents wrong assumptions in identity and market scoping | S | Needs live clients and Blizzard confirmation | M1 / post-M10 | Partly implemented: reported build values only; no ruleset assigned |

### Coexistence notes per top opportunity

- B-311 and B-313: our tooltips already defer to Auctionator and Syndicator; an adapter reads their data outside the game and never adds its own price tooltip line when they are loaded.
- B-314: Alts Forever already shows lockouts in game. Atlas adds cross-session reminders and planning, not another lockout window.
- B-315: Guidelime and RestedXP own the in-game guide. Atlas consumes only completion state.
- B-316: the export is a text file or clipboard string the user pastes; no addon code runs in the AH.
- B-321: if Alts Forever or Legacy Forever already expose the value in game, Atlas observes quietly and shows it in the companion.

## 7. Open questions and risks

1. CurseForge's own game-version filter and Interface mapping for Forever could not be read. Confirm manually before publishing the Atlas addon (links with B-007 and B-023).
2. Variable names marked unverified above must be pinned from source or a consented sample before an adapter is written. Exception: the B-311 Auctionator import was written against an assumed layout, labelled unverified and rejecting unknown shapes; it still needs a consented sample before its numbers are trusted. Several source repositories (Auctionator, Syndicator, Baganator) are not reachable on GitHub, so a consented local sample or the published release package is the only route. Syndicator was read from its published Wago release package (B-313). BagSync's repository is public and was read at a pinned commit (B-313).
3. Licence classification differs by addon. Reading a user-chosen file is not the same as redistributing code or data. Reuse of GPL-2.0 or all-rights-reserved material is blocked unless the licence is reviewed.
4. Popularity numbers are lifetime, cross-flavor and relayed by a fan site. Use them only to rank, not to size the Forever audience.
5. Realm identity: the 20 November hotfix blanks realm names and caused duplicate characters in Altoholic ([article](https://wowforeveraddons.com/articles/altoholic-wow-forever)). Every adapter needs the same dedup rule as the Alts Forever adapter.
6. All Forever-only mechanics above come from addon authors and a fan site, not Blizzard documentation.
