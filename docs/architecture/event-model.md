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
