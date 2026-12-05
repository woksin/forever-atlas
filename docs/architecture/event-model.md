# M0–M1 event model

This is the design for the local account bridge. See [branch status](../STATUS.md) for implementation and verification status.

## Events

| Event | Event source | Payload |
| --- | --- | --- |
| `WorkspaceCreated` | `WorkspaceId` | `WorkspaceName Name`, `bool IsDemo` |
| `AccountExportImported` | `ImportBatchId` | `WorkspaceId`, `BatchKey`, `AccountAlias`, `SourceName`, `SourceVersion`, `long ExportGeneration`, `GameBuild`, `DateTimeOffset ExportedAt`, `int CharacterCount`, `bool IsDemo` |
| `CharacterObserved` | `CharacterId` | `WorkspaceId`, `ImportBatchId`, `AccountAlias`, `SourceCharacterKey`, `CharacterName`, `string? Class`, `string? Race`, `int? Level`, `string? Faction`, `GameRegion`, `GameRuleset`, `DateTimeOffset ObservedAt`, `bool IsDemo` |
| `InventorySectionObserved` | `CharacterId` | `ImportBatchId`, `InventoryContainer Container`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedItem> Items` |
| `EquipmentObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<EquippedItem> Slots` |
| `ProfessionsObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `IEnumerable<ObservedProfession> Skills` |
| `CurrencyObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `DateTimeOffset? ObservedAt`, `Copper? Copper` |

The import records a present section as one event even when its completeness is explicitly unknown. An absent section emits no event. Inventory emits one event per container, not extra events for each item. Staleness is a read-time calculation; it is not a fact to append.

## Read models

| Read model | Storage and source | Key fields and access |
| --- | --- | --- |
| `Workspace` | `Workspaces`, projection of `WorkspaceCreated` | `WorkspaceId`, name, demo flag, creation time from event context. Live `AllWorkspaces`. |
| `ImportBatch` | `ImportBatches`, projection of `AccountExportImported` | `ImportBatchId`, workspace, batch key, source/version/generation, export/import times, character count, demo flag. Live `ImportHistory(workspaceId)` and key-based import decision read. |
| `CharacterDirectoryEntry` | `CharacterDirectoryEntries`, scalar reducer | `CharacterId`, workspace and identity, last observation and demo flag, bank/bags/currency completeness, currency amount/time. Live `CharactersInWorkspace(workspaceId)`. |
| `CharacterDetail` | `CharacterDetails`, reducer with nested sections stored as JSON on SQLite | `CharacterId`, identity, bags, bank, equipment, professions, currency, contributing import batches. `CharacterById` uses Chronicle's keyed lookup. |
| `AccountSummary` | Query only; reads scalar directory data | `SummaryForWorkspace` returns character and stale counts, nullable observed liquid copper, unknown currency/bank counts, demo flag, and latest observation time. Stale means last observed more than seven days ago. Only complete, known currency contributes to the total; no complete observations means `null`, not zero. |

Character identity updates when the incoming identity observation is at least as recent as the current one. Each section merges independently: known supersedes unknown, unknown cannot erase known, newer supersedes older, and complete supersedes partial at equal times. Exact duplicates do not change the view. See [ADR 0003](../decisions/0003-import-idempotency-and-section-merge.md) and [ADR 0004](../decisions/0004-live-queries-via-chronicle-readmodels.md).

## Scenario: account discovery and idempotency (§8.1)

- **Given** workspace W, paired device D, and an addon export for two characters. One has a blank realm, complete gear, observed bags, and unknown bank. **When** batch B is imported, **then** both roster records show source and observation time, no realm is invented, and the bank remains unknown. The scenario's inventory total uses observed bags only; the M1 liquid-copper summary is separate and does not value items.
- **Given** B has already been accepted, **when** it is received again, **then** no new character events or duplicate item or sale facts are recorded beyond any operational retry metadata.
- **Given** a second device D2 is mapped to the same character, **when** it contributes older gear and newer bank data, **then** current gear remains the newer observation and the bank becomes known. If identity is ambiguous, keep the new observation unlinked until confirmed. Pairing and ambiguous identity resolution are part of the product scenario, not automatic realm inference in M1.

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
| `PinSectionSource` | `SectionSourcePreferenceSet` | `CharacterId` |
| `SkipLevelingStep` | `LevelingStepSkipped` | `CharacterId` |
| `DeferLevelingStep` | `LevelingStepDeferred` | `CharacterId` |
| `CreateRaidPlan` | `RaidPlanCreated` | new `RaidPlanId` |
| `RescheduleRaidPlan` | `RaidPlanRescheduled` | `RaidPlanId` |
| `CancelRaidPlan` | `RaidPlanCancelled` | `RaidPlanId` |
| `AcknowledgePrepItem` | `PrepChecklistItemAcknowledged` | `RaidPlanId` |

A raid plan stores the planned instant in UTC; the time zone is display metadata.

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

## Goal tree edits (B-343)

| Command | Event | Event source | Payload |
| --- | --- | --- | --- |
| `EditAccountGoal` | `AccountGoalEdited` (`account-goal-edited`) | `WorkspaceId` | `AccountGoalId GoalId`, `GoalTarget Target`, `CharacterId[] Owners`, `DateTimeOffset? Deadline` |

`Target` contains the measure and only that measure's fields. An empty owner list means workspace scope; a null deadline in the event clears the date. The command can also keep the current deadline unchanged. The event replaces these authored fields on the existing goal. It does not replace the goal's definition, links or completion mark. The event's recorded time supplies the edit audit line; the deadline revision advances only when the deadline changes. Neither is an observation or a new milestone. See [ADR 0164](../decisions/0164-edit-goal-details.md).

## Agenda week plan (B-349, ADR 0158)

A planned block is the player's intention for a day. Each block is its own event source (`WeekBlockId`). `Day` is a calendar date written `yyyy-MM-dd` and `StartMinute` a wall-clock minute, both in the player's own local time; neither is an instant. No event here is an observation of the game, and none says an activity was done.

| Event | Appended by | Payload | Meaning |
|---|---|---|---|
| `workspace-week-block-indexed` | `PlaceWeekBlock` (also workspace import), on the workspace stream | `BlockId` | The block belongs to the workspace. `WorkspaceContents.WeekBlockIds` keeps the ids so deletion removes a block its read model has not projected yet. |
| `week-block-placed` | `PlaceWeekBlock` (also workspace import) | `WorkspaceId`, `CharacterId?`, `Kind` (`farm`, `craft`, `other`), `Title`, `Day`, `StartMinute` (0–1439), `Minutes` (5–720), `Source` (`manual`, `today-plan`, `workshop-plan`), `SourceId?` | The player put a block on a day. `SourceId` points at the saved Today recommendation or Workshop plan it was placed from, for display only. |
| `week-block-moved` | `MoveWeekBlock` | `Day`, `StartMinute`, `Minutes` | The player changed the day, start or length. |
| `week-block-removed` | `RemoveWeekBlock` | none | The player took the block off the week. It does not mean done. |

| Read model | Purpose |
|---|---|
| `WeekBlock` | Reducer per block; query `WeekBlocksInWorkspace`. Removed by `week-block-removed` and by `workspace-item-removed` when the workspace is deleted. |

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

## Market wanted items (B-364, ADR 0170)

| Event | Event source | Payload |
| --- | --- | --- |
| `WantedItemSet` (`wanted-item-set`) | `WorkspaceId` | `CharacterId OwnerId`, `int ItemId`, `long? TargetCopper`, `string? Note` |
| `WantedItemRemoved` (`wanted-item-removed`) | `WorkspaceId` | `CharacterId OwnerId`, `int ItemId` |

`SetWantedItem` requires a catalog observation and an active owner in the workspace (`RetiredAt == null`). It replaces the entry for the owner/item pair, or adds it if absent. `RemoveWantedItem` removes the pair, even after the owner retires. `WantedList` folds both events and is removed by `WorkspaceDeleted`. `WantedItemsInWorkspace` joins that intent to retained character and holdings evidence on read. The Market view uses the existing price query in the owner’s scope; price, threshold status and observed completion are not events.

The optional `wantedItems` workspace snapshot section restores `WantedItemSet` events after character identity decisions are applied, skipping missing or retired owners and counting them in an import warning. See [ADR 0170](../decisions/0170-workshop-wanted-items.md).
