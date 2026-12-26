# M0–M1 event model

This is the design for the local account bridge. See [branch status](../STATUS.md) for implementation and verification status.

## Events

| Event | Event source | Payload |
| --- | --- | --- |
| `WorkspaceCreated` | `WorkspaceId` | `WorkspaceName Name`, `bool IsDemo` |
| `AccountExportImported` | `ImportBatchId` | `WorkspaceId`, `BatchKey`, `AccountAlias`, `SourceName`, `SourceVersion`, `long ExportGeneration`, `GameBuild`, `DateTimeOffset ExportedAt`, `int CharacterCount`, `bool IsDemo` |
| `CharacterObserved` | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `AccountAlias`, `SourceCharacterKey`, `CharacterName`, `string? Class`, `string? Race`, `int? Level`, `string? Faction`, `GameRegion`, `GameRuleset`, `DateTimeOffset ObservedAt`, `bool IsDemo` |
| `CharacterContextSet` (`character-context-set`) | `CharacterId` | Optional region, ruleset and faction. `SetCharacterContext` records a one-time ruleset assignment while the character's ruleset is `Unknown` ([ADR 0257](../decisions/0257-ruleset-scope.md)). |
| `InventorySectionObserved` | `CharacterId` | `ImportBatchId`, `InventoryContainer Container`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedItem> Items` |
| `RepairQuoteObserved` (`repair-quote-observed`) | `CharacterId` | `ImportBatchId`, `ExportedRepairQuote Quote` (`DateTimeOffset ObservedAt`, `long Copper`) |
| `CharacterAddonCostObserved` (`character-addon-cost-observed`) | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `ExportedAddonCost Reading`: `ObservedAt`, nullable `MemoryKiB`, `CpuMilliseconds` and `SavedVariablesEstimatedBytes` |
| `CharacterSpecObserved` (`character-spec-observed`) | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `ExportedSpecSnapshot` with partial completeness, `ObservedAt`, nullable client name, ordered tree indexes and nullable points, `Unverified: true` |
| `EquipmentObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<EquippedItem> Slots` |
| `ProfessionsObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedProfession> Skills` |
| `CurrencyObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `Copper? Copper` |

| `AdapterLayoutDriftDetected` | `WorkspaceId` | `AdapterId`, bounded `Differences[]` of fixed `Path`, `Expected`, `Actual` categories |
| `PinnedAdapterImportAccepted` | `WorkspaceId` | `AdapterId` (only for adapters without a shared successful-import batch receipt) |

The import records a present section as one event even when its completeness is explicitly unknown. An absent section emits no event. The optional spec snapshot is an exception: only a first reading or a newer, different reading emits `CharacterSpecObserved`. `WorkspaceImportIndexed` carries the optional changed spec index entries for protected import decisions. Inventory emits one event per container, not extra events for each item. Bags and bank `ObservedItem` now have optional `VendorSellCopper`; older event payloads replay with unknown prices. `EquipmentObserved` already carries per-slot durability and its observation time. `CharacterDetail` keeps the newest dated repair quote independently of equipment; imports lacking a quote leave the last quote in place. Staleness is a read-time calculation; it is not a fact to append.

An Atlas account or workspace snapshot import can append a partial, unverified addon cost reading. No section means no event. `CharacterAddonCost` retains only the newest reading and is removed on `character-removed-with-workspace` (history: `workspace-item-removed`); `AddonCostsInWorkspace` is live. Estimates and missing metrics are not performance verdicts. Quest reward values write no events. See [ADR 0225](../decisions/0225-own-addon-cost-quest-rewards-and-farm-sources.md).

## Unverified client observations (B-428, B-429)

| Event | Event source | Payload |
| --- | --- | --- |
| `EventCalendarObserved` (`event-calendar-observed`) | `WorkspaceId` | `Rows[]`: fixed `Kind` (`holiday` or `world`), client `Title`, `ObservedAt`, `ReportedEndAt` |
| `ApiCapabilitiesObserved` (`api-capabilities-observed`) | `WorkspaceId` | `Rows[]`: allowlisted `Group`, fixed `State` (`answered`, `absent`, `empty`), `FirstSeenAt`, `LastSeenAt` |

Optional import sections produce no observation event for an absent, empty or unchanged section. Calendar rows are positive sightings, not schedule entries or verified facts; a repeat of the same UTC day, kind, title and end is not a new fact. `WorkspaceContents` reduces to at most 256 sightings and unions first/last times by API group and state. No API payload, error text, or actor identity is recorded by the probe. Workspace snapshots preserve both sections; the read-only live query exposes them separately from verified content. See [ADR 0216](../decisions/0216-calendar-and-capability-probe.md).

## Own addon diagnostics (B-451, B-452)

| Event | Event source | Payload |
| --- | --- | --- |
| `AddonInventoryReported` (`addon-inventory-reported`, existing) | `WorkspaceId` | Existing bounded inventory report plus optional `OwnInstallIssues`: allowlisted diagnostic codes only. Absent on older reports. |
| `AddonObserverErrorsObserved` (`addon-observer-errors-observed`) | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `ExportedObserverErrors` v1: capture time and up to 32 rows with fixed observer ID, fixed message, count, first/last failure times and optional numeric versions. |

The latest inventory report supplies the install guidance; a report without the optional field is not a clean check. The character ledger retains the latest dated snapshot without summing overlapping imports; an absent section does not change it. `character-removed-with-workspace` (history: `workspace-item-removed`) removes the projected ledger. It travels with each character in portable snapshots; the local install report does not. Neither diagnostic changes inventory completeness or verified compatibility. See [ADR 0227](../decisions/0227-own-addon-diagnostics.md).

## Read models

| Read model | Storage and source | Key fields and access |
| --- | --- | --- |
| `Workspace` | `Workspaces`, projection of `WorkspaceCreated` | `WorkspaceId`, name, demo flag, creation time from event context. Live `AllWorkspaces`. |
| `ImportBatch` | `ImportBatches`, projection of `AccountExportImported` | `ImportBatchId`, workspace, batch key, source/version/generation, export/import times, character count, demo flag. Live `ImportHistory(workspaceId)` and key-based import decision read. |
| `CharacterDirectoryEntry` | `CharacterDirectoryEntries`, scalar reducer | `CharacterId`, workspace and identity, last observation and demo flag, bank/bags/currency completeness, currency amount/time. Live `CharactersInWorkspace(workspaceId)`. |
| `CharacterSpecSnapshot` | Character-scoped reducer of `CharacterSpecObserved`; removed by `character-removed-with-workspace` (history: `workspace-item-removed`) | `CharacterId`, `WorkspaceId`, latest distinct dated spec snapshot. Live `SpecSnapshotForCharacter(workspaceId, characterId)`. |
| `CharacterDetail` | `CharacterDetails`, reducer with nested sections stored as JSON on SQLite | `CharacterId`, identity, bags, bank, equipment, professions, currency, contributing import batches. `CharacterById` uses Chronicle's keyed lookup. |
| `AccountSummary` | Query only; reads scalar directory data | `SummaryForWorkspace` returns character and stale counts, nullable observed liquid copper, unknown currency/bank counts, demo flag, and latest observation time. Stale means last observed more than seven days ago. Only complete, known currency contributes to the total; no complete observations means `null`, not zero. |

| `AdapterDriftReport` | Workspace reducer of `AdapterLayoutDriftDetected` and `PinnedAdapterImportAccepted`; removed on workspace deletion | One latest diagnostic per adapter, occurrence times from event context. Combines with non-demo `ImportBatch` history; a later successful import clears the finding. These technical events are not mapped into workspace export. |

Character identity updates when the incoming identity observation is at least as recent as the current one. Each section merges independently: known supersedes unknown, unknown cannot erase known, newer supersedes older, and complete supersedes partial at equal times. Exact duplicates do not change the view. See [ADR 0003](../decisions/0003-import-idempotency-and-section-merge.md) and [ADR 0004](../decisions/0004-live-queries-via-chronicle-readmodels.md).

## Scenario: account discovery and idempotency (§8.1)

- **Given** workspace W, paired device D, and an addon export for two characters. One has a blank realm, complete gear, observed bags, and unknown bank. **When** batch B is imported, **then** both roster records show source and observation time, no realm is invented, and the bank remains unknown. The scenario's inventory total uses observed bags only; the M1 liquid-copper summary is separate and does not value items.
- **Given** B has already been accepted, **when** it is received again, **then** no new character events or duplicate item or sale facts are recorded beyond any operational retry metadata.
- **Given** a second device D2 is mapped to the same character, **when** it contributes older gear and newer bank data, **then** current gear remains the newer observation and the bank becomes known. If identity is ambiguous, keep the new observation unlinked until confirmed. Pairing and ambiguous identity resolution are part of the product scenario, not automatic realm inference in M1.

## Workspace merge (ADR 0161)

| Event | Event source | Payload |
| --- | --- | --- |
| `WorkspaceExportMerged` | `WorkspaceId` | `string Fingerprint` (SHA-256 of the file's text), `WorkspaceMergedSection[] Sections` (`string Section`, `WorkspaceMergeChoice Choice`, `int Entries`, `int Skipped`) |

| Read model | Storage and source | Key fields and access |
| --- | --- | --- |
| `WorkspaceMergeLedger` | Reducer of `WorkspaceExportMerged` and `WorkspaceDeleted` | `WorkspaceId`, the last 500 merged files with fingerprint, the section codes a merge wrote an entry for (closed for that file) and merge time. Read by key in `PreviewWorkspaceMerge` and `MergeWorkspaceExport`; emptied when the workspace is deleted. |

`MergeWorkspaceExport` appends the events of the chosen entries (the same events a new-workspace import records) and `WorkspaceExportMerged` together. `PreviewWorkspaceMerge` appends nothing.

Since B-388 (ADR 0191) a merge can also record `week-block-placed`, `character-roles-set`, `character-gold-reserve-set`, `wanted-item-set`, `restock-template-saved`, `character-identities-linked`, `character-identity-absorbed`, `character-link-suggestion-dismissed` and `character-archived`. No event type or payload changed. Both commands also read `WantedList`, `CharacterIdentityLedger` and `RestockTemplateBook` by workspace key; in `MergeWorkspaceExport` these reads guard the append.

Since B-389 (ADR 0200) a new-workspace import and a merge can also record `production-plan-saved`, `production-plan-step-inputs-recorded`, `PlanStepCompleted` and `WorkspaceProductionPlanIndexed` for a restored saved plan, and a new-workspace import replays retained currency snapshots as `currency-balances-observed` with their observed times. No event type was added. `PlanSaved` (`production-plan-saved`) has one new optional property, `DateTimeOffset? RestoredSnapshotAt`, written only by the import and omitted when null. `SavedPlan` has a new field `bool IsRestored`, and its `SnapshotAt` is the restored time until the plan is recomputed.

## M7 — Progression events, commands and read models

Unbuilt and unverified; data comes from the synthetic fixture catalog ([ADR 0060](../decisions/0060-progression-fixture-catalog-and-scoring.md)). Design: [m7-progression](../design/milestones/m7-progression.md).

### Observed events (from import)

| Event | Event source | Payload |
| --- | --- | --- |
| `QuestStateObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `CompletedQuestIds`, `ActiveQuestIds` |
| `ReputationObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedFaction>` (`FactionId`, `ReputationStanding`, `int? Value`, `int? Max`) |
| `AttunementStateObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedAttunement>` (`AttunementKey`, `AttunementState`) |

Like inventory, one event per present section; an absent section emits none.

### Commands and events (user intent)

| Command | Event | Event source |
| --- | --- | --- |
| `SaveCustomStatWeights` | `CustomStatWeightsSaved` | new `WeightSetId` |
| `SelectTargetBuild` | `TargetBuildSelected` | `CharacterId` |
| `RetireTargetBuild` | `TargetBuildRetired` | `CharacterId` |
| `SetGearUpgradeGoal` | `GearUpgradeGoalSet` | `CharacterId` |
| `CloseGearUpgradeGoal` | `GearUpgradeGoalClosed` | `CharacterId` |
| `MarkQuestCompleteManually` | `QuestMarkedCompleteManually` | `CharacterId` |
| `SetReputationGoal` | `ReputationGoalSet` | `CharacterId` |
| `CloseReputationGoal` | `ReputationGoalClosed` | `CharacterId` |
| `SetLevelingPreferences` | `LevelingPreferencesSet` | `CharacterId` |
| `SetLevelingQueueOrder` | `LevelingQueueOrderSet` (`leveling-queue-order-set`) | `WorkspaceId` |
| `PinSectionSource` | `SectionSourcePreferenceSet` | `CharacterId` |
| `SetCharacterRoles` | `CharacterRolesSet` (`character-roles-set`) | `CharacterId` |
| `SetCharacterGoldReserve` | `CharacterGoldReserveSet` (`character-gold-reserve-set`) | `CharacterId` |
| `SkipLevelingStep` | `LevelingStepSkipped` | `CharacterId` |
| `DeferLevelingStep` | `LevelingStepDeferred` | `CharacterId` |
| `CreateRaidPlan` | `RaidPlanCreated` | new `RaidPlanId` |
| `RescheduleRaidPlan` | `RaidPlanRescheduled` | `RaidPlanId` |
| `CancelRaidPlan` | `RaidPlanCancelled` | `RaidPlanId` |
| `AcknowledgePrepItem` | `PrepChecklistItemAcknowledged` | `RaidPlanId` |

A raid plan stores the planned instant in UTC; the time zone is display metadata.

`LevelingQueueOrderSet` carries the complete ordered `CharacterId[] CharacterIds` chosen by the player (empty clears it). Duplicate, missing, retired and out-of-workspace characters are refused. `WorkspaceDeleted` removes the workspace-keyed `LevelingQueueOrder`. `LevelingQueueInWorkspace` joins that order with active characters and their retained observations on read; no estimates or rested XP are stored. See [ADR 0174](../decisions/0174-alt-leveling-queue.md).

`CharacterRolesSet` replaces the player's complete role set (`CharacterRole[] Roles`: main, banker, crafter, farmer); an empty set clears it. The command checks that the character belongs to the workspace and has no `RetiredAt`. The `CharacterDetail` reducer retains roles across observations, archive/restore and link/unlink. The live directory overlays roles for active entries only; linking never transfers roles to the kept entry. Workspace files may carry `characterRoles` by character ID, including inactive assignments, and restore them through the existing identity mapping. `character-removed-with-workspace` (history: `workspace-item-removed`) removes the character document and its roles. See [ADR 0169](../decisions/0169-character-roles.md).

### Read models

| Read model | Notes |
| --- | --- |
| `CatalogStatus` | Query: fixture catalog version, coverage counts, stat keys, weight sets, not-modeled list. |
| `StatWeightSet` | Custom weight sets per workspace. |
| `CharacterGearPlan` | Target builds and upgrade goals per character. |
| `UpgradeCandidates` | Query: active weights, per-slot comparison, candidates with score, delta and bucket; null score and `Unknown` bucket when unknowable. |
| `AcquisitionGraph` | Query: acquisition paths, prerequisites and alt ownership/transfer state for an item. |
| `QuestJournal`, `QuestLog` | Observed and manual quest evidence per character; observation wins over a manual mark and conflicts are reported. |
| `AttunementProgress`, `AttunementChains` | Attunement state and step chains from observed and manual evidence. |
| `ReputationProgress` | Standing, goals and estimated source effort per faction. |
| `LevelingRoute` | Query: constrained route from the fixture quest graph and preferences; not stored. |
| `TrainingNeeds` | Query: training needs per character. |
| `RaidPlan`, `RaidReadiness`, `ContentJournal` | Raid plans, per-character readiness, and content history. |
| `ProgressionOverview` | Hub cards and upcoming raids across characters. |

## PvP progress (B-424, ADR 0214)

| Event | Event source | Payload |
| --- | --- | --- |
| `PvpProgressObserved` (`pvp-progress-observed`) | `CharacterId` | `WorkspaceId`, `BatchId`, `Source`, `Progress` (version, partial completeness, capture time, unverified flag, optional rank, balances, weekly readings, threshold/cap bounds and reset instant). |
| `PvpBonusWeekNoteSet` (`pvp-bonus-week-note-set`) | `WorkspaceId` | `ResetDate` (`yyyy-MM-dd`), `Text` (up to 300 characters). Both null clear the note. |

`CharacterPvpProgress` retains the newest capture intact; a missing section emits no event. `character-removed-with-workspace` (history: `workspace-item-removed`) removes the character projection. The cross-alt query joins active workspace characters to these observations. The app computes distances and applies Agenda reset rules on read, without storing estimates. `SetPvpBonusWeekNote` is restricted to an active, non-demo workspace. `PvpBonusWeekNote` stores one optional player note and is removed by `WorkspaceDeleted`. Its contents never enter the PvP calculations. Undo reuses `PvpBonusWeekNoteSet` ([ADR 0218](../decisions/0218-undo-gdkp-place-notes.md)). See [ADR 0214](../decisions/0214-pvp-progress-observations.md).

## Alt gold distribution (B-365, ADR 0173)

`CharacterGoldReserveSet` carries `long? ReserveCopper`: non-negative whole copper, including explicit zero, or null to clear. The command writes a change only for an active character in the named workspace. `CharacterDetail` retains it across observations and identity changes, and `character-removed-with-workspace` (history: `workspace-item-removed`) removes it with that document. The optional `characterGoldReserves` workspace section maps the old character IDs through the existing import identities. `GoldDistributionOverview` derives comparisons and suggested manual transfers from active `CharacterDetail` rows, and shows character-scoped needs from `GoldGoalBook`. Calculations and suggestions produce no events. See [ADR 0173](../decisions/0173-alt-gold-distribution.md).

## Goal tree edits (B-343)

| Command | Event | Event source | Payload |
| --- | --- | --- | --- |
| `EditAccountGoal` | `AccountGoalEdited` (`account-goal-edited`) | `WorkspaceId` | `AccountGoalId GoalId`, `GoalTarget Target`, `CharacterId[] Owners`, `DateTimeOffset? Deadline` |

`Target` contains the measure and only that measure's fields. An empty owner list means workspace scope; a null deadline in the event clears the date. The command can also keep the current deadline unchanged. The event replaces these authored fields on the existing goal. It does not replace the goal's definition, links or completion mark. The event's recorded time supplies the edit audit line; the deadline revision advances only when the deadline changes. Neither is an observation or a new milestone. See [ADR 0164](../decisions/0164-edit-goal-details.md).

## Raid prep to restock (B-361, ADR 0167)

| Command | Existing event | Event source |
| --- | --- | --- |
| `AddRaidPrepToRestock` | `restock-profile-saved` (`WorkspaceId`, `CharacterId`, full merged `Items`) | `RestockProfileId.For(workspace, character)` |

On the player's request, a checklist assignment's item requirements become stock targets for its character. A higher existing target wins; rows and notes for other items are preserved. Repeating the copy when all targets are covered appends nothing. There is no new event type or requirement-to-profile link. `RestockProfile` is the same reducer used by the manual editor and optional workspace `restockProfiles` export/import. `workspace-item-removed` removes it on deletion. Readiness, observations, and calculated shortfalls are read-side evidence, not events.

## Class and role restock templates (B-381, ADR 0185)

| Command | Event | Event source |
| --- | --- | --- |
| `SaveRestockTemplate` | `restock-template-saved` (`TemplateId`, `Name`, optional `Class` and `Role`, `Items` with `ItemId`, `TargetQuantity`, optional `Note`) | `WorkspaceId` |
| `RemoveRestockTemplate` | `restock-template-removed` (`TemplateId`) | `WorkspaceId` |

`RestockTemplateBook` replaces or removes a definition by ID and is removed by `workspace-deleted`. Effective restock targets are read-side data based on active roster class, `character-roles-set` and personal profiles; neither template application nor roster changes write a copy to a character stream. A personal target takes precedence over inherited targets; see [ADR 0185](../decisions/0185-class-restock-templates.md) for template overlap rules. The optional workspace `restockTemplates` section backs up definitions, not expanded targets, and is restored on new-workspace import but not merged into existing workspaces.

## Goal tree checklist measure (B-358)

`AccountGoalDefined` (`account-goal-defined`) and `AccountGoalEdited` (`account-goal-edited`) can carry `Target.Measure = SubGoals` (7). This target has no measure-specific fields. Older goals keep the measure already recorded. Checklist completion, deadlines as Agenda rows, and item-name matching are all derived on read; none introduces an event or records a game observation. The existing account-goal export/import carries the target, links, and player completion marks; workspace deletion still clears the workspace goal tree. See [ADR 0168](../decisions/0168-goal-tree-gaps.md).

## Agenda week plan (B-349, ADR 0158)

A planned block is the player's intention for a day. Each block is its own event source (`WeekBlockId`). `Day` is a calendar date written `yyyy-MM-dd` and `StartMinute` a wall-clock minute, both in the player's own local time; neither is an instant. No event here is an observation of the game, and none says an activity was done.

| Event | Appended by | Payload | Meaning |
|---|---|---|---|
| `workspace-week-block-indexed` | `PlaceWeekBlock` (also workspace import), on the workspace stream | `BlockId` | The block belongs to the workspace. `WorkspaceContents.WeekBlockIds` keeps the ids so deletion removes a block its read model has not projected yet. |
| `week-block-placed` | `PlaceWeekBlock` (also workspace import) | `WorkspaceId`, `CharacterId?`, `Kind` (`farm`, `craft`, `other`), `Title`, `Day`, `StartMinute` (0–1439), `Minutes` (5–720), `Source` (`manual`, `today-plan`, `workshop-plan`, `goal-schedule`), `SourceId?` | The player put a block on a day. `SourceId` points at the saved Today recommendation or Workshop plan it was placed from, for display only. For `goal-schedule` (ADR 0262) it is the account goal, and the schedule proposal counts the block against that goal's duration. |
| `week-block-moved` | `MoveWeekBlock` | `Day`, `StartMinute`, `Minutes` | The player changed the day, start or length. |
| `week-block-removed` | `RemoveWeekBlock` | none | The player took the block off the week. It does not mean done. |
| `play-windows-set` | `SetPlayWindows` (also workspace import), on the workspace stream | `Windows`: `Weekday` (0–6, Sunday 0), `StartMinute` (0–1439), `Minutes` (15 up to the end of the day) | The player stated when they can usually play, replacing any earlier statement (ADR 0262). Empty clears it. Local clock time, not an instant. |

| Read model | Purpose |
|---|---|
| `WeekBlock` | Reducer per block; query `WeekBlocksInWorkspace`. Removed by `week-block-removed` and by `workspace-item-removed` when the workspace is deleted. |
| `PlayWindowAvailability` | Reducer per workspace; query `PlayWindowsInWorkspace`. Absent while no window is stated; removed by `workspace-deleted`. The goal schedule proposal itself is computed in the client and not stored. |

`SavedRecommendation` gained the query `RecommendationsForPlan` (no event change) so the planner can tell which steps of a saved Today plan are farm or crafting steps.

Workspace export writes the blocks as the optional `weekBlocks` section without `SourceId`; import replays them through `PlaceWeekBlockValidator` with new ids (ADR 0136 pattern).

## Character identity links and archive (B-348)

Unbuilt and unverified. Design: [ADR 0160](../decisions/0160-character-identity-links-and-archive.md).

### Events

| Event | Event source | Payload |
| --- | --- | --- |
| `CharacterIdentitiesLinked` (`character-identities-linked`) | `WorkspaceId` | `CharacterId KeptCharacterId`, `CharacterId AliasCharacterId` |
| `CharacterIdentitiesUnlinked` (`character-identities-unlinked`) | `WorkspaceId` | `CharacterId KeptCharacterId`, `CharacterId AliasCharacterId` |
| `CharacterLinkSuggestionDismissed` (`character-link-suggestion-dismissed`) | `WorkspaceId` | `CharacterId EarlierCharacterId`, `CharacterId LaterCharacterId` |
| `CharacterIdentityAbsorbed` (`character-identity-absorbed`) | `CharacterId` (the alias) | `WorkspaceId`, `CharacterId IntoCharacterId` |
| `CharacterIdentityReleased` (`character-identity-released`) | `CharacterId` (the alias) | `WorkspaceId`, `CharacterId FromCharacterId` |
| `CharacterArchived` (`character-archived`) | `CharacterId` | `WorkspaceId` |
| `CharacterRestored` (`character-restored`) | `CharacterId` | `WorkspaceId` |

A link or unlink appends its workspace event and its alias event in one append. While a link stands, an account import records every event of the alias on the kept character's stream; the `CharacterObserved` payload still names the observed account alias and source key. Auction mail streams stay keyed by the character the export names, so a mail seen before and after a link is one stream; the payload carries the routed character.

### Commands

| Command | Event source | Appends |
| --- | --- | --- |
| `LinkCharacterIdentities(WorkspaceId, KeptCharacterId, AliasCharacterId)` | `WorkspaceId` | `CharacterIdentitiesLinked`, `CharacterIdentityAbsorbed` |
| `UnlinkCharacterIdentities(WorkspaceId, AliasCharacterId)` | `WorkspaceId` | `CharacterIdentitiesUnlinked`, `CharacterIdentityReleased` |
| `DismissCharacterLinkSuggestion(WorkspaceId, EarlierCharacterId, LaterCharacterId)` | `WorkspaceId` | `CharacterLinkSuggestionDismissed`; nothing when the pair is already dismissed |
| `ArchiveCharacter(WorkspaceId, CharacterId)` | `CharacterId` | `CharacterArchived` |
| `RestoreCharacter(WorkspaceId, CharacterId)` | `CharacterId` | `CharacterRestored` |

### Read models

| Read model | Change |
| --- | --- |
| `WorkspaceContents` | `IdentityRoutes` (alias id, kept id) from the link events. `ImportAccountExport` reads it to choose the stream. Cleared on `WorkspaceDeleted`. |
| `CharacterIdentityLedger` | New reducer keyed by `WorkspaceId`: confirmed links with the time confirmed, and dismissed pairs. Removed on `WorkspaceDeleted`. |
| `CharacterDirectoryEntry` | `ArchivedAt`, `IsLinkedAlias`, and `RetiredAt`, set while either holds. `CharactersInWorkspace` returns entries without `RetiredAt`. |
| `CharacterDetail` | `ArchivedAt`, `LinkedInto`, `RetiredAt` and `FirstObservedAt`. An observation routed from an alias updates the name and sections but not the entry's own account alias and source key. |
| `CharacterIdentityReview` | Query only: `IdentityReviewForWorkspace(workspaceId)` returns suggested links, confirmed links and archived characters. Suggestions are computed on read and never stored. |

### Scenarios

- **Given** Foo with goals and pins, and a later import in which Foo is gone and Bar appears on the same account with the same class and a level not lower, **then** the review and the data-quality inbox suggest Foo → Bar and nothing is linked. **When** the player confirms, **then** Bar leaves the roster and Foo keeps its goals and pins.
- **Given** that link, **when** a newer SavedVariables export containing Bar is imported, **then** its events are recorded on Foo's stream and the roster shows the character under the name Bar. **When** the same file is imported again, **then** nothing is recorded.
- **Given** that link, **when** the player undoes it, **then** Bar is on the roster again with what was observed for it before the link, and the next import of Bar is recorded on Bar.
- **Given** an archived character, **when** it is imported again, **then** its observations are recorded and it stays archived until the player restores it.
- **Given** a workspace file whose `characterIdentityDecisions` links an alias twice or forms a chain, **when** it is imported, **then** the file is refused and nothing is appended. **Given** a decision naming a character the file does not hold, **then** that decision is left out and counted and the rest is imported.

## Recurring custom reminders (B-360)

Design: [ADR 0165](../decisions/0165-recurring-custom-reminders.md).

| Event | Event source | Payload and effect |
| --- | --- | --- |
| `RecurringReminderCreated` (`recurring-reminder-created`) | New `ReminderId` | `WorkspaceId`, optional `CharacterId`, `Text`, `Recurrence` (`StartDate`, `LocalTime`, `TimeZoneId`, `IntervalDays`), resolved UTC `DueAt`. |
| `WorkspaceRecurringReminderIndexed` (`workspace-recurring-reminder-indexed`) | `WorkspaceId` | `ReminderId`; appended with creation or import. Workspace deletion uses the index and projected reminder IDs, appends `reminder-removed-with-workspace` (history: `workspace-item-removed`) on each reminder stream, and clears the index. |
| `ReminderOccurrenceAdvanced` (`reminder-occurrence-advanced`) | `ReminderId` | Pending `DueAt`, resolved `NextDueAt`, `Skipped` (false when marked done). If the pending instant matches, the reducer replaces it and clears the snooze. |

`CreateRecurringReminder` and `AdvanceReminder` append the new facts. The existing `ReminderSnoozed` (`reminder-snoozed`) has an optional `OccurrenceDueAt` guard used for recurring snoozes only; old payloads still apply to one-off reminders. `ReminderCreated` and `ReminderCompleted` remain unchanged; the latter also closes a series on Stop repeating. A missing optional `Recurrence` in the `Reminder` read model or portable export means one-off. `RemindersInWorkspace` joins the live character directory and excludes missing or retired owners without altering history. There is no clock-driven append.

## Event prep windows (B-435, ADR 0222)

| Event | Event source | Payload and effect |
| --- | --- | --- |
| `PrepWindowCreated` (`prep-window-created`) | `WorkspaceId` | `PrepWindowId WindowId`, `PrepWindowDetails Details`. Adds the window if its key is absent. |
| `PrepWindowEdited` (`prep-window-edited`) | `WorkspaceId` | Same payload; replaces details only for an existing window. |
| `PrepWindowRemoved` (`prep-window-removed`) | `WorkspaceId` | `PrepWindowId WindowId`. Removes the window. |

`PrepWindowDetails` carries the title, UTC start and end, place, lead hours, wanted item IDs, optional player note and optional copied unverified `CalendarSighting`. `PrepWindowBook` folds those events in the workspace stream and is removed by `WorkspaceDeleted`. Create and edit validate the intervals, new wanted selections and calendar provenance against the workspace. No reminder occurrence, price, price note interpretation or inferred event schedule is persisted. The optional `prepWindows` workspace snapshot section validates dates, fields, bounds and unique IDs before restore; restore appends creates and guarded merge appends only new IDs. The snapshot omits removed windows and the edit trail; the offline deployment backup retains the event store and read-model sink. See [ADR 0222](../decisions/0222-event-prep-window.md).

## Soft-reserve memos and own loot receipts (B-444, ADR 0230)

| Event | Event source | Payload and effect |
| --- | --- | --- |
| `SoftReserveSet` (`soft-reserve-set`) | `WorkspaceId` | `SoftReserveDetails Details`, `DateTimeOffset NotedAt`. Upserts by own `CharacterId`, UTC week start, raid, and catalog item ID or typed name; the rest of the details are raid date, optional note and optional loot tool. |
| `SoftReserveCleared` (`soft-reserve-cleared`) | `WorkspaceId` | `SoftReserveKey Key`. Clears the memo for that key. |
| `OwnLootObserved` (`own-loot-observed`) | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `ExportedOwnLoot Evidence` (version, observation time and rows of item ID and receipt time). Retains up to 128 distinct recent receipts for the exact source character. |

`SoftReserveBook` replays the memo events; `WorkspaceDeleted` clears the book and `character-removed-with-workspace` (history: `workspace-item-removed`) clears `CharacterOwnLoot`. Export/restore retains memo time and replays the set events; add-only merge never replaces a live memo. The view joins own character, item ID and a later receipt in the same UTC week without recording a verification or award event. No loot history or other-player data is read. Trade chat (B-456) reads stacks and own asks and copies text; it writes no events. See [ADR 0230](../decisions/0230-d-soft-reserves-and-trade-chat.md).

## Market wanted items (B-364, ADR 0170)

| Event | Event source | Payload |
| --- | --- | --- |
| `WantedItemSet` (`wanted-item-set`) | `WorkspaceId` | `CharacterId OwnerId`, `int ItemId`, `long? TargetCopper`, `string? Note` |
| `WantedItemRemoved` (`wanted-item-removed`) | `WorkspaceId` | `CharacterId OwnerId`, `int ItemId` |

`SetWantedItem` requires a catalog observation and an active owner in the workspace (`RetiredAt == null`). It replaces the entry for the owner/item pair, or adds it if absent. `RemoveWantedItem` removes the pair, even after the owner retires. `WantedList` folds both events and is removed by `WorkspaceDeleted`. `WantedItemsInWorkspace` joins that intent to retained character and holdings evidence on read. The Market view uses the existing price query in the owner’s scope; price, threshold status and observed completion are not events.

The optional `wantedItems` workspace snapshot section restores `WantedItemSet` events after character identity decisions are applied, skipping missing or retired owners and counting them in an import warning. See [ADR 0170](../decisions/0170-workshop-wanted-items.md).

## Gear target board (B-434, ADR 0221)

| Event | Event source | Payload |
| --- | --- | --- |
| `GearTargetSet` (`gear-target-set`) | `WorkspaceId` | `CharacterId CharacterId`, `int Slot`, `int ItemId` |
| `GearTargetCleared` (`gear-target-cleared`) | `WorkspaceId` | `CharacterId CharacterId`, `int Slot`, `int ItemId` |

`SetGearTarget` requires an active character in the workspace and allows a positive item ID without a catalog observation. A slot can hold multiple distinct target IDs. `ClearGearTarget` removes only the specified tuple, and `WorkspaceDeleted` removes the workspace's `GearTargetList`. The live board joins the list to retained character observations and the character's market. Holdings, coverage and ask ranges are evidence on read, never events or a ranking.

The optional portable `gearTargets` section restores `GearTargetSet` events after identity decisions. As for wanted items, targets with missing or retired owners are omitted with a warning. Merging adds new tuples and does not clear any destination targets. See [ADR 0221](../decisions/0221-gear-target-board.md).

## Place notes (B-425, ADR 0209)

| Event | Event source | Payload |
| --- | --- | --- |
| `PlaceNoteSaved` (`place-note-saved`) | `WorkspaceId` | `PlaceNoteId Id`, `PlaceNoteDetails Details`: required zone and note, optional X and Y map percentages (each 0–100), optional attachment with kind and key. Goal and item keys are IDs; rare, vendor and farm-spot keys are player labels. |
| `PlaceNoteRemoved` (`place-note-removed`) | `WorkspaceId` | `PlaceNoteId Id`. |
| `PlaceNoteRestored` (`place-note-restored`) | `WorkspaceId` | `PlaceNoteId Id`, `PlaceNoteDetails Details`, `DateTimeOffset SavedAt`. Undo of an edit or removal preserves the earlier save time. |

`SavePlaceNote` creates or changes a note; `RemovePlaceNote` removes one currently held in the workspace. `PlaceNoteBook` folds the events by note ID, stamps the last save from event context and is cleared by `WorkspaceDeleted`. `PlaceNotesInWorkspace` derives the list and safe clipboard line on read; neither clipboard text nor game actions are events. Workspace restore and merge append `PlaceNoteSaved` with remapped IDs and the saved time from the optional `placeNotes` snapshot section. The journal lists these changes and can undo them ([ADR 0218](../decisions/0218-undo-gdkp-place-notes.md)). See [ADR 0209](../decisions/0209-place-notes-and-waypoint-text.md).

## Reputation farming evidence (B-376, ADR 0182)

`SetFarmSessionReputationGoal` writes `FarmSessionReputationGoalSet` (`farm-session-reputation-goal-set`) on the `FarmSessionId` stream. Its only payload is nullable `FactionKey Faction`: null clears the assignment. The session already identifies the workspace and character, so a faction identifies the reputation goal without creating a second goal identity. `FarmSession` folds the assignment; replay does not invent links for old sessions.

`ReputationObservationHistory` projects a bounded window of dated `ReputationObserved` facts on the `CharacterId` stream. `ReputationSessionRates` joins active character, open goals, linked farm sessions and their numeric observations on read. Rates, samples and effort estimates are not events. `character-removed-with-workspace` (history: `workspace-item-removed`) removes both the history and the farm session with its assignment. Neither the new event nor the observation history is added to workspace export/import. See [ADR 0182](../decisions/0182-reputation-rates-from-sessions.md).

## Undo and recent changes (B-373, ADR 0179)

| Event | Event source | Payload |
| --- | --- | --- |
| `AccountGoalsRestored` (`account-goals-restored`) | `WorkspaceId` | `AccountGoalId GoalId`, `RestoredGoal[] Goals` (ID, name, target, owners, deadline, parent, dependencies, defined, done-mark and last-edited times, deadline revision), `RestoredDependencies[] Dependents` (`AccountGoalId GoalId`, `AccountGoalId[] DependsOn`: the goal's full ordered list from before the archive, which replaces its current list) |
| `AccountGoalEditUndone` (`account-goal-edit-undone`) | `WorkspaceId` | `AccountGoalId GoalId`, `GoalTarget Target`, `CharacterId[] Owners`, `DateTimeOffset? LastEditedAt`. Never carries a deadline; the deadline revision is unchanged. |
| `ChangeUndone` (`change-undone`) | `WorkspaceId` | `long ChangeId` (sequence number of the event that made the undone change) |

| Command | Appends |
| --- | --- |
| `UndoChange(WorkspaceId, long ChangeId)` | The compensating event for the entry (`AccountGoalArchived`, `AccountGoalRenamed`, `AccountGoalEditUndone`, `AccountGoalLinked`, `AccountGoalCompletionMarked`, `AccountGoalsRestored`, `WantedItemSet` or `WantedItemRemoved`), then `ChangeUndone`. Reads `RecentChanges`, `GoalTree`, `WantedList`, `GoldGoalBook` and `CollectionGoalBook` by key. Refused unless the earlier state returns exactly: the entry is missing, already undone, itself an undo, older than 7 days, of a kind without an inverse (done mark cleared, deadline changed), stale because a later change touched a goal or wanted item it involves, a parent or dependency link cannot be recovered in full, or a linked gold goal or collection target is closed or gone. |

| Read model | Storage and source | Key fields and access |
| --- | --- | --- |
| `RecentChanges` | Reducer on the workspace stream of the goal tree events, `AccountGoalsRestored`, `AccountGoalEditUndone`, `WantedItemSet`, `WantedItemRemoved`, `ChangeUndone` and `WorkspaceDeleted` | `WorkspaceId`, the last 50 entries (event sequence number, time, kind, keys of the goals or wanted item it touches, authored state before the change, undone flag, the entry it undoes) and its own copy of the current goals and wanted items. Read by key in `UndoChange`; removed by `WorkspaceDeleted`. |
| `RecentChangeRow` | Query only | `RecentChangesInWorkspace(workspaceId)` returns the entries of the last 7 days, newest first, each with `UndoAvailability`. |

`GoalTree` folds `AccountGoalsRestored` by adding the goals back and replacing each listed dependent's dependency list, and `AccountGoalEditUndone` by writing the earlier target, owners and edit time. No event is deleted or rewritten by an undo, and observation events are never folded into `RecentChanges`. Not in export or import.

## Undo for the remaining kinds (B-407, ADR 0202)

| Event | Event source | Content |
| --- | --- | --- |
| `ReminderCreationUndone` (`reminder-creation-undone`) | `ReminderId` | None. The reminder leaves the `Reminder` read model. |
| `ReminderChangeUndone` (`reminder-change-undone`) | `ReminderId` | `DateTimeOffset DueAt`, `DateTimeOffset? SnoozedUntil`: the reminder is open again with these. |
| `WeekBlockRestored` (`week-block-restored`) | `WeekBlockId` | The fields of `WeekBlockPlaced` and `DateTimeOffset PlacedAt`. |
| `MailRoutingRuleRestored` (`mail-routing-rule-restored`) | `MailRoutingRuleId` | The fields of `MailRoutingRuleDefined` and `DateTimeOffset DefinedAt`. |
| `RestockProfileSaveUndone` (`restock-profile-save-undone`) | `RestockProfileId` | `WorkspaceId`, `CharacterId`, `RestockTarget[] Items`, `DateTimeOffset? SavedAt`. No `SavedAt` removes the profile. |
| `StreamChangeUndone` (`stream-change-undone`) | The stream of the undone change | `long ChangeId` (sequence number of the event that made the undone change) |

All six are appended only by `UndoChange` and `UndoChanges`.

| Command | Appends |
| --- | --- |
| `UndoChange(WorkspaceId, long ChangeId, Guid? StreamId)` | With `StreamId`: the compensating event for the entry of that stream's `StreamChanges` (one of the events above, or `WeekBlockRemoved`, `WeekBlockMoved`, `MailRoutingRuleRemoved`, `MailRoutingRuleUpdated`, `ItemReserveSet`, `CharacterRolesSet`, `CharacterRestored`, `SellKeepItemChanged`), then `StreamChangeUndone`, both on that stream. Without it, as before; a character link entry appends `CharacterIdentitiesUnlinked` on the workspace stream, `CharacterIdentityReleased` on the alias and `ChangeUndone`. Also reads `WorkspaceContents`, and `CharacterDetail` and the `MailRoutingRule` count where the rule of the original command needs them. |
| `UndoChanges(WorkspaceId, long[] ChangeIds, Guid[]? StreamIds)` | The same per change, newest first across streams, in one append. `StreamIds` names the streams whose journals are read. |

| Read model | Fed by | Content |
| --- | --- | --- |
| `StreamChanges` | Reducer on each reminder, week block, mail routing rule, item reserve, restock profile, character and sell preferences stream: the player-entered events of that stream, the events above and the removal fact of its workspace-deletion family (`<family>-removed-with-workspace`; history: `workspace-item-removed`) | `ChangeStreamId`, `WorkspaceId?` (missing while no folded event named it), the last 10 entries (sequence number, time, kind, part touched, authored state before the change, label, owner, item, correlation ID) and the current authored state. |
| `RecentChanges` | Also `CharacterIdentitiesLinked` and `CharacterIdentitiesUnlinked` | Entries gain `OtherCharacterId` (the kept character of a link). |
| `RecentChangeRow` | Query only | Merges both, at most 100 rows, and gains `StreamId`, `Label` and `OtherCharacterId`. |

`Reminder`, `WeekBlock`, `MailRoutingRule` and `RestockProfile` fold the new events of their own stream. No event is deleted or rewritten, and no observation event is folded into `StreamChanges`.

## Undo for GDKP and notes (ADR 0218)

`StreamChanges` also folds the GDKP ledger events on `LedgerEntryId`, including the shared `LedgerEntryVoided` only for a journal with a GDKP entry. `RecentChanges` folds place note events (tracked per note ID) and the singleton `PvpBonusWeekNoteSet` on `WorkspaceId`. These journal entries retain the authored state before and after each change. There are no new commands or journal markers. The same undo commands append `LedgerEntryVoided`, `GdkpCashRevised` or `GdkpCashUnvoided` and then `StreamChangeUndone` on the ledger stream; for the workspace notes they append `PlaceNoteRemoved`, `PlaceNoteRestored` or `PvpBonusWeekNoteSet` and then `ChangeUndone` on the workspace stream.

A protected read of the current authored model must match the recorded after-state. A later, not-undone change to the same entry blocks undo even if its fields happen to match. Group simulation folds the compensation into both the journal and the authored model. Workspace backup schema and merge rules are unchanged: export reads current active GDKP entries, surviving place notes and the optional PvP note, not the compensation or journal events. See [ADR 0218](../decisions/0218-undo-gdkp-place-notes.md).

## Bulk edit and group undo (B-374, ADR 0189)

No new event. A bulk edit issues the existing single-row commands (`EditAccountGoal`, `MarkAccountGoalCompletion`, `ArchiveAccountGoal`, `SetWantedItem`, `RemoveWantedItem`, `SaveRestockProfile`, `CompleteReminder`, `SnoozeReminder`) once per changed row. Deleting saved views in bulk is one write to browser storage.

| Command | Appends |
| --- | --- |
| `UndoChanges(WorkspaceId, long[] ChangeIds)` | For each change, newest first: the same compensating event as `UndoChange`, then `ChangeUndone`. All in one append on the workspace stream. 1 to 25 distinct IDs. Reads `RecentChanges`, `GoalTree`, `WantedList`, `GoldGoalBook` and `CollectionGoalBook` by key. Each change is decided with the `UndoChange` rules against the state the earlier compensations in the group would leave, folded with the `RecentChanges`, `GoalTree` and `WantedList` reducers. If any change is refused, missing, or would be pushed out of the 50-entry list before its turn, nothing is appended. |

`RecentChanges` entries and `RecentChangeRow` gain an optional `CorrelationId` (`Guid?`), taken from `EventContext.CorrelationId` of the event behind the entry. The browser uses it to find the exact entries its own bulk commands recorded; entries reduced earlier have none. No other read model changes. Not in export or import.

## Backtest result: aggregated observations (B-010, ADR 0201)

No new event. `BacktestItemResult`, carried by `BacktestCompleted` (`backtest-completed`) and by the `BacktestRun` read model, gains an optional `int? AggregatedObservations`: how many of the item's observations were hourly or daily medians of pruned observations. The change is additive; events appended before it have no value and read as null. An aggregated observation can be part of the history a model sees, but it is never the realized price of a cutoff: such a cutoff is counted in `MissingRealized`.

## Player-entered GDKP ledger (B-420)

See [ADR 0208](../decisions/0208-manual-gdkp-ledger.md). These events record only the player's own gold movements, not bids or an observed balance change.

| Event | Event source | Payload |
| --- | --- | --- |
| `GdkpCashRecorded` (`gdkp-cash-recorded`) | `LedgerEntryId` | `WorkspaceId`, optional `CharacterId`, `GdkpRaidName`, `GdkpRaidDate` (`yyyy-MM-dd`), `CashDirection`, positive `Copper` |
| `GdkpCashRevised` (`gdkp-cash-revised`) | `LedgerEntryId` | optional `CharacterId`, `GdkpRaidName`, `GdkpRaidDate`, `CashDirection`, positive `Copper` |
| `WorkspaceGdkpCashIndexed` (`workspace-gdkp-cash-indexed`) | `WorkspaceId` | `Guid EntryId`; appended with creation and used by workspace deletion |
| `LedgerEntryVoided` (`ledger-entry-voided`, reused) | `LedgerEntryId` | None; the entry stays in history but is absent from active views, totals and workspace exports |
| `GdkpCashUnvoided` (`gdkp-cash-unvoided`) | `LedgerEntryId` | None; undo restores a voided GDKP entry to active views, totals and workspace exports without changing its authored fields |

## Instance-entry cap settings (B-427, ADR 0207)

`SetInstanceEntryCap` continues to append `InstanceEntryCapSet` (`instance-entry-cap-set`, `WorkspaceId`, `int EntriesPerHour`). `SetInstanceEntryDailyCap` appends `InstanceEntryDailyCapSet` (`instance-entry-daily-cap-set`, `WorkspaceId`, `int EntriesPerDay`). Both target `InstanceTrackerId.For(WorkspaceId)` and accept 1–100. The `InstanceEntryLog` reducer updates only the corresponding nullable limit; existing logs retain their hourly setting and have no daily setting. Workspace deletion already removes the tracker by this key. The settings and manual instance-entry log are not part of workspace export/import. Counts, reported defaults and the range are not persisted. See [ADR 0207](../decisions/0207-instance-entry-cap-range.md).

## Observed XP gains (B-417, ADR 0213)

`XpGainsObserved` (`xp-gains-observed`) belongs to the character stream and carries `WorkspaceId`, `ImportBatchId`, section `ObservedAt` and bounded `ObservedXpSpan[]` evidence. `CharacterExperience` retains eight stretches by stable ID, preferring a closed stretch or one with more gains over an earlier export of it. Workspace deletion removes the read model. The live leveling ETA query combines it with the roster and played-time evidence; activity rates, sample counts and the supplemental next-level scenario are not events.

## Observed deaths (B-415, ADR 0213)

`DeathsObserved` (`deaths-observed`) belongs to the character stream and carries `WorkspaceId`, `ImportBatchId`, section `ObservedAt` and bounded `ObservedDeath[]` records without a cause field. `CharacterDeaths` retains the latest 128 records by stable ID, independent of any `JourneyMomentsRecorded` from AutoBiographer. It is removed on workspace deletion. The timeline and linked farm session details query it by workspace and character; session counts are derived by timestamp, with no event or change to the farm session contract.
## Observed travel, purse and farm loot (B-410–412, B-439)

| Fact | Stream | Evidence / read model |
| --- | --- | --- |
| `RealmClockObserved` (`realm-clock-observed`) | Character | Workspace, import batch, region and the addon’s realm name, minute of day and server timestamp from the same scan. `CharacterRealmClock` keeps the newest reading; the workspace query returns the freshest reading per region and realm. It is not a clock tick or a user edit. |
| `CharacterHearthObserved` (`character-hearth-observed`) | Character | Import batch and dated bind text / hearthstone remaining seconds, independently optional in one reading. `CharacterHearth` retains the newest reading. Characters and the server login-route planner use this unverified context; it does not rank stops. |
| `CharacterFlightMapObserved` (`character-flight-map-observed`) | Character | Import batch and dated map reading per zone where opened; node names are positive evidence only. `CharacterFlightMaps` keeps the latest per zone for active-roster comparison. Missing character/zone pairs are unknown. |
| `FarmLootRecorded` (`farm-loot-recorded`) | Farm session | Optional `sourceKind` marks a client-confirmed receipt; absent means legacy bag gains or manually recorded loot, not evidence of a receipt. Unknown values normalize to `unknown`. The journal retains quantities by kind without assigning subsequent sales to a kind. |
| `FarmSessionEndedWithoutValuation` (`farm-session-ended-without-valuation`) | Farm session | Optional `lootCapture` retains partial and client-unverified flags on a finished addon session, including one with no matching receipts. |
| `FarmSessionCoinMovementObserved` (`farm-session-coin-movement-observed`) | Farm session | Finished addon session only. Bounded in/out copper buckets and a gap flag; optional loot-cause in-copper breakdown by source kind. The journal keeps it separate from recorded cash. Activity Yield compares fully observed purse rates separately from realized cash; no transaction or ledger event is implied. |

These addon API readings are unverified on Forever (B-007). The optional fields are absent on old exports, and replay does not infer any missing readings. See [ADR 0212](../decisions/0212-observed-travel-and-purse.md) and [ADR 0225](../decisions/0225-own-addon-cost-quest-rewards-and-farm-sources.md).

## Combat log observations (B-426, ADR 0217)

| Fact | Source | Payload / replay |
|---|---|---|
| `CombatLogImported` (`combat-log-imported`) | Deterministic workspace + raw file SHA-256 | Workspace, hash, time range of retained observations, partial flag; own-character death times/known zone and observed raid segments (instance, start and observed boundary where available, own character IDs, timed item uses, boss attempt times and known outcomes). No participant names or game GUIDs, raw file/lines, spell table, damage, healing, threat, or cause of death. |
| `WorkspaceCombatLogIndexed` (`workspace-combat-log-indexed`) | `WorkspaceId` | Imports index the receipt stream in the same append, guarding deduplication, the receipt cap and deletion. |

`CombatLogFile` folds each receipt once and is removed by `combat-log-removed-with-workspace` (history: `workspace-item-removed`). Raid attempt/use counts are computed on read; restock uses a separate dated positive sample and does not alter depletion estimates or targets. A workspace export carries the bounded facts only, with character IDs remapped on restore or merge. Exact-hash duplicates are not added. Forever's format is unverified (B-007); the parser fixture is synthetic.

## Trainer visits and watched quests (B-436, B-437, ADR 0223)

| Fact | Stream | Payload / replay |
|---|---|---|
| `TrainerVisitsObserved` (`trainer-visits-observed`) | `CharacterId` | Workspace and import batch IDs; dated partial visits with client trainer name, optional service count and bounded service rows. `CharacterTrainerVisits` retains the newest reading per trainer name (8 trainers). The Training view and leveling queue calculate target-level scenarios on read; no recommendation or purchase is an event. |
| `WatchedQuestsObserved` (`watched-quests-observed`) | `CharacterId` | Workspace and import batch IDs; dated authored watch list revision and partial dated signals for its IDs. `CharacterWatchedQuests` keeps the newest list and newest reading per still-watched ID; an explicit empty list clears it. Groups and the cross-character comparison are read views, not prerequisite or completion events. |

Both read models are removed by `character-removed-with-workspace` (history: `workspace-item-removed`). Exports copy retained evidence, using the same character identity and scoped import path as other observations. These facts do not imply complete listings or a complete quest history. See [ADR 0223](../decisions/0223-trainer-visits-and-watched-quests.md).

## Bag families and gold waiting in mail (B-448, B-449, ADR 0231)

| Existing fact | Stream | Additive payload and replay |
|---|---|---|
| `StorageContainerCapacityObserved` (`storage-container-capacity-observed`) | `CharacterId` | Optional `BagFamily` on each bounded container row. Existing observations replay without a mask. Bags and bank retain independent capacity dates and source. Known specialty space and the keyring do not count as room for arbitrary mail. |
| `MailExpiriesObserved` (`mail-expiries-observed`) | `CharacterId` | Optional per-row `AttachedMoneyCopper` and snapshot `AttachedMoneyComplete`. Older expiry facts remain valid but do not imply a waiting-gold amount. Newer snapshots replace, not sum, the prior rows. A complete no-money result clears waiting gold; no collection or ledger event is inferred. |

Workspace snapshots carry the retained capacity and inbox evidence with its own date/provenance; existing character routing, limits and duplicate guards apply. `character-removed-with-workspace` (history: `workspace-item-removed`) deletes both read models. Waiting gold does not feed net worth, goal progress or the purse/ledger. See [ADR 0231](../decisions/0231-bag-families-and-inbox-gold.md).

## Advisor external sharing (B-115)

| Event | Event source | Payload |
| --- | --- | --- |
| `AiExternalSharingConsented` (`ai-external-sharing-consented`) | `WorkspaceId` | `AiProviderKind Kind`, `ProviderHost Host`, `Guid Revision` |
| `AiExternalSharingRevoked` (`ai-external-sharing-revoked`) | `WorkspaceId` | `Guid Revision` |

Consent time comes from the event context. Neither event carries a key or user text. See [ADR 0275](../decisions/0275-ai-gateway-consent-and-egress.md).

## Supply drive (B-651, ADR 0376)

All events are on the workspace event source. Every payload starts with `WorkspaceId`. None holds a member label.

| Event | Other properties |
| --- | --- |
| `SupplyDriveStarted` (`supply-drive-started`) | `DriveId`, `Name`, `Date` |
| `SupplyNeedAdded` (`supply-need-added`) | `DriveId`, `NeedId`, `ItemId`, `Amount` |
| `SupplyNeedAmountChanged` (`supply-need-amount-changed`) | `DriveId`, `NeedId`, `Amount` |
| `SupplyNeedRemoved` (`supply-need-removed`) | `DriveId`, `NeedId` |
| `SupplyPromised` (`supply-promised`) | `DriveId`, `NeedId`, `EntryId`, `MemberId`, `Amount` |
| `SupplyPromiseWithdrawn` (`supply-promise-withdrawn`) | `DriveId`, `EntryId` |
| `SupplyHandedIn` (`supply-handed-in`) | `DriveId`, `NeedId`, `EntryId`, `MemberId`, `Amount` |
| `SupplyHandInVoided` (`supply-hand-in-voided`) | `DriveId`, `EntryId` |
| `SupplyDriveClosed` (`supply-drive-closed`) | `DriveId` |

`SupplyDriveBook` is reduced per workspace. Withdrawn entries and removed lines stay as receipts, so a late retry does not bring them back.
