# ADR 0101: Client quest observations and SavedVariables evidence

**Status:** Accepted for B-315. Layouts checked against pinned source; no live capture verified.

## Decision

The Atlas addon reports client-exposed active quest IDs and names (where readable), and completed IDs from the separate completion API. Both are partial observations with independent times. The addon never promotes ready-to-turn-in log entries to completions. The app keeps this evidence, manual marks, and imported third-party lists distinct. Progression shows IDs even without catalog coverage and never substitutes fixture names for real observations. Neither §11.12 nor §11.13 names a concrete Forever attunement chain, so no quest IDs or attunement rules were added.

Only user-selected files are imported. The bounded Lua literal reader does not execute Lua; raw files and source character labels are not audited or retained in events. The user confirms the source character and a target already in the same non-demo workspace. A Chronicle receipt uses a deterministic key scoped to workspace, Atlas character, source character label and the hash of the unchanged file contents; retrying the same mapping and bytes is a no-op. A new file replaces that source's displayed snapshot, leaving other sources untouched. Third-party evidence has unknown observation time; the UI shows the separate import time. It is not an account snapshot and cannot change the client log, quest eligibility or attunement state.

## Source pins and fields

### Questie — supported

- [Questie/Questie at `84fb343c35a1d00c5af5d983a39e6f27f246b180`](https://github.com/Questie/Questie/tree/84fb343c35a1d00c5af5d983a39e6f27f246b180). The [licence](https://github.com/Questie/Questie/blob/84fb343c35a1d00c5af5d983a39e6f27f246b180/LICENSE.md) describes GPLv3-covered contributors and historic contributions to be treated as All Rights Reserved when in doubt. No code, QuestieDB data, guide content, or assets are redistributed.
- `Questie_Forever.toc` declares account-wide `QuestieConfig` and a separate `QuestieConfigCharacter`, which is **not** the source of the completion map. `Questie.lua` opens `QuestieConfig` through `Libs/AceDB-3.0/AceDB-3.0.lua`; the latter keys the `char` section by its client-specific character label.
- Import only `QuestieConfig.char[characterLabel].complete[questId] == true` for positive integer IDs. `Modules/Quest/QuestieQuest.lua` populates it through `Modules/QuestieCompat.lua` (`GetQuestsCompleted`); `Modules/Quest/Lifecycle/QuestLifecycle.lua` also writes or removes flags, including internally maintained eligibility markers. These are **Questie flags** rather than proof that every ID reflects a recorded turn-in. `false`, absent entries, tracked-quest preferences, other profile fields, and names/times are not imported.

### RestedXP Guides — supported, leveling tracker only

- [RestedXP/RXPGuides at `20d585c85ed642c378eb776f8ef1dccfea691efa`](https://github.com/RestedXP/RXPGuides/tree/20d585c85ed642c378eb776f8ef1dccfea691efa); root licence is CC BY-NC-SA 4.0. No files, algorithms, guide/route text or paid content are redistributed. The adapter reads only facts from the user's own file.
- `RXPGuides_Vanilla.toc` declares per-character `RXPCTrackingData`. `LevelingTracker.lua` opens the AceDB in `SetupData` and `QUEST_TURNED_IN` writes only XP-awarding turn-ins while the tracker is active. `libs/AceDB-3.0/AceDB-3.0.lua` persists `profileKeys[characterLabel] = profileName` and `profiles[profileName]`.
- Use the sole `RXPCTrackingData.profileKeys` binding and its `profiles[profileName]` table. Require its nonempty `trackedGuid` and reject profiles with an existing `levelsArchive` payload because the source's GUID-change path preserves old level data. Read `levels[positiveLevel].quests[zoneLabel][positiveQuestId] = positiveXpReward`. Persist only IDs, never the GUID, zone labels, level, or XP. Unsupported/ambiguous profiles and archives are not imported. `RXPCData` guide step/checklist progress is **not** quest evidence. There is no verified complete history, active log, quest name or observation timestamp in the supported tracker fields.

### Guidelime — blocked

- [max-ri/Guidelime at `07d634a34cf5e53ae067e49700ef544fbad5b85e`](https://github.com/max-ri/Guidelime/tree/07d634a34cf5e53ae067e49700ef544fbad5b85e); `Guidelime/Guidelime-Camelot.toc` declares All Rights Reserved. Nothing is imported or redistributed.
- `Guidelime/CurrentGuide.lua` persists `GuidelimeDataChar.progress[guide][step]` entries such as `stepText`, `completed` and `skip`, including migrated/manual checklist state; these are not character quest flags. `Guidelime/Events.lua` emits optional `[QT …]` text into account-wide `GuidelimeData.recordedSteps` during guide recording, without reliable per-entry character attribution. Neither is a verifiable per-character quest history or active log.

## Consequences

A compatible user file may contain no importable records. Other addon versions may change layout without a distinguishable schema version. A refresh of the compatibility scan picks up the pinned layouts in the registry; addon presence or matching Interface alone is not proof of an importable file. Verify client API availability and import/replay against captured files before treating the adapters as operationally verified.
