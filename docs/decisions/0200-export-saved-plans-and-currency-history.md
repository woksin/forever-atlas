# ADR 0200 — Export and import of saved production plans and currency history

**Status:** Accepted for B-389. Not built, tested or run on this track, and no specs are written for it.

## Context

[ADR 0136](0136-workspace-import.md) listed two gaps in the workspace export. Saved production plans ([ADR 0028](0028-b-saved-production-plan-snapshots.md)) were not in the file, so a backup lost what the player planned. Of the currency history ([ADR 0139](0139-character-currencies.md)) only the newest observation per character was in the file, so period comparisons in a restored workspace had nothing to compare.

Both carry dated evidence. A saved plan is a snapshot: its prices, stock and steps are from the moment it was computed. A currency snapshot is an observation with its own time and source. Restoring either must keep that age visible and must not change what the workspace holds as current.

## Decision

The export gets two optional trailing sections. The schema version stays 2, and a file without them imports as before.

| Section | Holds | New-workspace import | Merge |
| --- | --- | --- | --- |
| `productionPlans` | Each saved plan that is not archived: old plan id, name, the snapshot as last computed (inputs, steps, transfers, purchases with the time each price was observed, reagents, catalog version), step inputs, ticked steps, snapshot time | Restored with the original snapshot time | Add new only |
| `currencyHistory` | Per character: the retained dated observations (at most 32), each with observed time, source, completeness and balances | Replayed with the original observed times | Not merged; listed in `NotMergedSections` |

### Saved plans

A plan is restored as the advice it was. The importer records the snapshot the file holds and computes nothing: no price lookup, no holdings read, no catalog read. So a restored plan is never repriced silently.

- **Events.** The existing ones, on a plan id derived from the workspace and the old id: `PlanSaved`, `ProductionPlanStepInputsRecorded` (only when the file has step inputs; a plan saved before they were recorded stays without), one `PlanStepCompleted` per ticked step, and `WorkspaceProductionPlanIndexed`. No new event type.
- **One additive property.** `PlanSaved` gets an optional `RestoredSnapshotAt`, written only by the import and absent from every event recorded before. Without it the plan could not say it was restored. `SavedPlan` shows that time as `SnapshotAt` and sets `IsRestored`. The first recompute records a fresh snapshot and clears the mark. For a restored plan the recompute is recorded also when the fresh plan is identical to the snapshot (otherwise a recompute with an unchanged fingerprint records nothing), and the plan page offers it with a note that it confirms the plan in this workspace and clears the manual checks.
- **The note.** The plan page shows a warning that the prices, stock and steps are from the snapshot time and were not checked here, and to recompute before buying or crafting. The plan list marks the plan as restored with that time. The import preview names the section as restored with the prices of the saved date.
- **Characters.** A snapshot names the chosen crafter, the producer, each craft step's crafter and each transfer's sender by character id. These are moved to the ids of the new workspace through `characterIdentities`. A plan that names a character the import cannot place is left out whole and counted in a warning (`productionPlanCharacterNotFound`). No plan is restored with a dangling character.
- **Items and recipes.** A snapshot holds the name of every item and recipe next to its id, and reads nothing from the workspace's observed item catalog. There is no item reference that can dangle. The recipe need not exist in this version's recipe catalog: the snapshot records its own catalog version, and a recompute reports a recipe it no longer knows.
- **Fingerprint and revision.** The fingerprint is computed from the snapshot as recorded here, so a later preview is compared with what this workspace holds. The revision is derived from the workspace and the old plan id.
- **Validation.** The file is not trusted. Inputs must pass the workshop's own check (`PlanInputs.IsValid`) and the name the save command's rule (1 to 120 characters); every list and text must be present; item and recipe ids must be positive; every quantity must be between 0 and 10^12 units (the planner stops at 50 million for a whole plan), and so must the total per item over the reagents and over the step inputs, so no sum over a plan's lines or over the plans of a workspace can overflow; every price and spend must be within 10^15 copper; texts have length caps (1,000 for a label, 8,000 for a note); step indices of ticked steps and step inputs must address a step of this snapshot; no plan id or ticked step is repeated. A plan that fails makes the import refuse the file, as every other invalid entry does. So that a backup always restores, the export writes an empty text or list where a snapshot recorded by an older version lacks one, and the checks are no stricter than what the workshop has written.
- **Not restored.** Archived plans, and the history of renames and recomputes. When a step was ticked off is not kept; that it was is.

### Currency history

Each retained snapshot is replayed as the existing `CurrencyBalancesObserved` on the character's stream, oldest first, with its observed time as both the event's observed time and its occurrence, and with its original source. The history reducer already keys a snapshot by time and source, so the replay rebuilds the history and a repeat changes nothing.

The balances a character holds now come from the character's own `currencyBalances` section, as before. The history never changes them: a history observation that the merge rule (`SectionProvenanceMerge.ShouldReplace`) would let stand in place of the file's current balances is left out and counted (`currencyHistoryNewerThanBalances`). So is every observation for a character without current balances in the file. The observation that is the current one is already replayed by the character section and is not recorded twice. It is the current one only when its time, source, completeness and rows all match. A retained observation with the same time and source but other rows is replayed when the rule keeps the current balances (on a tie the balances keep the first observation and the history the last, as in the workspace the file came from), and is otherwise left out and counted.

History for a character the file does not identify is left out with a warning (`currencyHistoryCharacterNotFound`).

### Merge

**Saved plans merge** through the shared plan of [ADR 0191](0191-merge-remaining-sections.md): the preview and the merge both run `WorkspaceMerge.Read` / `Planned` and the same builder, so the preview counts what is written.

- **Same plan when:** same normalised name, recipe, quantity, market key and chosen crafter (account alias and source key). The snapshot time is not part of the key, so a plan the workspace has recomputed is still that plan.
- **Choices:** skip, add new. A differing plan keeps the workspace's; a merge never replaces, reprices or archives a plan. Plans are read as an advisory snapshot (each has its own stream), which is why the section is add-only, as week blocks are.
- **Idempotent:** a plan the workspace holds is identical or differing, never new. Two plans of one file with the same key are one entry. The plan id carries the file's fingerprint and the ledger closes the section for that file, so no plan stream is written twice.
- **Left-out plans are reported.** The comparison does not filter a new plan by the characters it names. It reaches the builder, which leaves it out and counts it in a warning, so the preview and the merge both report the omission.
- **Retired characters:** a plan naming a character the workspace archived or linked into another, or that this merge retires, is left out whole (`productionPlanCharacterRetired`) and never moved to another character. A plan naming a character the file does not identify, or one that is not in the workspace and not merged with it, is left out (`productionPlanCharacterNotFound`).
- **Cap:** the workspace's open plans plus the new ones may not exceed 1,000; over that the section is marked over limit in the preview and offers only skip.
- An archived plan of the workspace is not compared, so a file's copy of it is added as a new plan.

**Currency history does not merge.** A workspace keeps 32 observations per character and reads them unguarded. Replaying a file's observations into it could push out the workspace's own, and an observation newer than the workspace's would replace the balances the character holds now. The section is listed in `NotMergedSections` with that reason; the preview and the result say so. Importing SavedVariables brings current balances in again.

### Caps

Checked on the parsed JSON before anything is materialised (`WorkspaceImportLimits`): 1,000 plans; 5,000 lines in each list of a plan (craft steps, transfers, purchases, assumptions, blockers, reagents, step inputs); 15,000 ticked steps; history for 5,000 characters, 32 snapshots each, 500 balances each. The event cap of one import (100,000) applies, and the export checks it too: before a download is handed out, the import's own builder counts the events the file would record, and above the cap the download is refused with an explanation. Many small currency observations can pass every other cap and the 16 MiB size limit and still exceed it. The export refuses to write a file over the plan caps and names the section, as it does for the other capped sections; nothing is cut to fit.

## Consequences

- A backup restores the plans the player works from, clearly dated, and the currency history for period comparisons.
- A mail routing rule that follows a saved plan is still left out by the import (ADR 0136): the rule section is planned before the plans and is not yet pointed at the restored plan id. Follow-on work.
- A workspace with more than 1,000 open plans cannot be exported until some are archived.
- The demo workspace is unchanged: demo workspaces are not imported.
- Nothing was built, tested or run. Specs are needed for: the round trip of both sections, a file without them, each cap, an invalid plan, each left-out warning, the current-balance guard, and a merge preview that equals the merge.
