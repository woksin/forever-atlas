# AutoBiographer journey import

**Source shape verified in public source; live Forever client not verified.** This is a read-only data integration with Aaron V-T's [AutoBiographer](https://github.com/AaronV-T/AutoBiographer), not an addon dependency. Format pinned to [commit `527bee0470d2d93ea0191bd22d42d3420795493e`](https://github.com/AaronV-T/AutoBiographer/tree/527bee0470d2d93ea0191bd22d42d3420795493e) (2026-12-04). We read [`AutoBiographer.toc`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/AutoBiographer.toc), [`Enum.lua`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/Enum.lua), [`Classes/Event.lua`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/Classes/Event.lua), [`Classes/Catalog.lua`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/Classes/Catalog.lua), [`Controller.lua`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/Controller.lua) and [`Main.lua`](https://github.com/AaronV-T/AutoBiographer/blob/527bee0470d2d93ea0191bd22d42d3420795493e/Main.lua).

## Licence

The repository has no licence file at the pinned commit and GitHub detected none. We treat it as **reference only**: our parser is our own, no upstream code or assets are copied, distributed or executed, and only the field names and numeric codes (facts about a file format) are recorded here. Revisit if the author adds a licence or objects.

## Data layout (verified)

- The TOC declares `SavedVariablesPerCharacter: AUTOBIOGRAPHER_CATALOGS_CHAR, AUTOBIOGRAPHER_EVENTS_CHAR, AUTOBIOGRAPHER_GEAR_CHAR, AUTOBIOGRAPHER_INFO_CHAR, AUTOBIOGRAPHER_LEVELS_CHAR, …` so the file is `AutoBiographer.lua` in a **character's own** `SavedVariables` folder. It does not contain the character's name; the app asks which character it belongs to.
- `AUTOBIOGRAPHER_EVENTS_CHAR` is an array of tables `{ Timestamp = time() (Unix seconds), Type, SubType, …fields }`. `SubType` (`EventSubType`) is the discriminator: BossKill 0, FirstAcquiredItem 1, FirstKill 2, GuildJoined 3, GuildLeft 4, GuildRankChanged 5, LevelUp 6, PlayerDeath 7, QuestTurnIn 8, SkillMilestone 9, SpellLearned 10, SubZoneFirstVisit 11, ZoneFirstVisit 12, ReputationLevelChanged 13, battleground and arena 14–19, Custom 20, StatisticMilestone 21, FirstEquippedItem 22.
- `AUTOBIOGRAPHER_CATALOGS_CHAR.UnitCatalog[id] = { Id, Name, UType, … }` with `UType` Creature 0, Pet 1, Player 2, GameObject 3, Unknown 4.
- `AUTOBIOGRAPHER_INFO_CHAR.PlayerGuid` is the character's GUID, when known.

## Supported and skipped event kinds

| Kind | `SubType` | Fields read |
| --- | --- | --- |
| Level reached | 6 `LevelUp` | `LevelNum` |
| Death | 7 `PlayerDeath` | `KillerCuid`, `KillerLevel`, `EnvironmentalType` (`Drowning`, `Falling`) |
| Zone first visit | 12 `ZoneFirstVisit` | `ZoneName` |
| Subzone first visit | 11 `SubZoneFirstVisit` | `SubZoneName` |
| Quest turn-in | 8 `QuestTurnIn` | `QuestId`, `QuestTitle` |
| Boss kill | 0 `BossKill` | `BossId`, `BossName` |

Every other `SubType` is skipped and counted by name in the preview (for example `FirstKill (3)`); an unknown `SubType` is counted as "Unrecognized event type" and an event of a supported kind with an unusable shape as "Malformed event". Nothing else is imported: gear, travel, levels table, snapshots, notes and tales are ignored. Pet and guild events are not read.

## Privacy

Other players' names are never kept. A death names the killer only when the catalog says the killer is a creature (`UType` 0); players and pets are recorded without a name. The addon's `PlayerGuid` is stored only as a one-way hash, used to refuse mixing two different AutoBiographer characters into one journey.

## Bounds and identity

- Parsed with the same bounded literal-only Lua parser as [Alts Forever](alts-forever.md): 16 MiB input, depth, string length and total entry limits (a file with very large catalogs can exceed the total entry limit and is then refused). At most 50,000 events; text fields at most 128 characters; timestamps must be between 2004 and 2100; levels 1–100.
- Each moment gets a stable key: a hash of kind, timestamp, level/id, name and cause plus an occurrence index for identical events. Re-importing the same or a later file adds only moments with unseen keys.
- Character matching is explicit: the file does not name its character, so the importer chooses a character of the workspace on its detail page; nothing is matched by name.

## In the app

`Characters/Journey`: `PreviewAutoBiographerJourney` (no events), `ImportAutoBiographerJourney` appends `JourneyMomentsRecorded` (event source = character id, up to 500 moments per event), and the `CharacterJourney` read model folds them oldest first and is removed with the workspace (`WorkspaceItemRemoved`). The character detail page shows a filterable timeline (levels, deaths, firsts) and time-to-level computed from consecutive level-up timestamps (includes offline time). Guess the date turns the moments, without deaths, into a five round game. Synthetic fixture: `fixtures/savedvariables/AutoBiographer.v1.lua`.
