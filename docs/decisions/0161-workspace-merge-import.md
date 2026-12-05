# 0161 — Merge a workspace export into an existing workspace

## Status

Accepted for B-347. Not built, tested, or run on this track.

## Context

Workspace import (ADR 0136) only makes a new workspace. A player with one workspace on a laptop and one on a desktop cannot combine them without entering goals and settings again. B-347 asks for a preview of a file against a live workspace and a merge with a choice per section, and needs rules for what counts as the same entry and what happens when two entries differ.

Ids cannot say which entries are the same: they are made per workspace. Timestamps cannot either: the same goal entered on two machines has two times.

## Decision

### Identity by natural key

Both sides are read as the portable file describes a workspace (`WorkspaceExportReader`, shared with the export), and entries are matched on what identifies them in both workspaces.

| Section | Identity |
|---|---|
| Characters | account alias + source character key |
| Item catalog | item id |
| World buff timer events | account alias + source + record id, as the timer log keeps one event per source and record id |
| Drop targets, mail routing rules, gold goals | normalised name (trimmed, inner spacing collapsed, case ignored) |
| Account goals | normalised names from the root goal down |
| Reminders | normalised text + character |
| Watchlist | market key + item id |
| Collection goals | kind + collectible id |
| Gear sets | character key + addon |
| Restock profiles, leveling preferences | character |
| Reputation goals | character + faction |
| Gear upgrade goals | character + slot |
| Pinned section sources | character + section |
| Deal and sell preferences | the thresholds are one entry; each excluded or keep item is its own |
| Other preferences | one entry for the workspace |

A character in another entry is named by alias + source key, a gold goal by its name, a tree goal by its name path.

### Matching

Entries with the same key and the same content pair off first and are **identical**. A remaining entry of the file is **conflicting** when an unpaired entry of the workspace has its key, and **new** otherwise. Timestamps and ids are not compared. For observed data the observation times are left out of the comparison too.

### Choices per section

| Kind | Sections | Choices |
|---|---|---|
| Observed data | characters, item catalog, world buff timers | skip, or import new and differing entries through the account importer, where the newest observation stands (ADR 0003) |
| Entries with an id | drop targets, mail routing rules, gold goals, account goals, reminders, watchlist, collection goals | skip, or add new entries. A conflicting entry keeps the workspace's version (accepted for v1) |
| Whole-entry settings | everything else | skip, add new and keep the workspace's where they differ, or add new and take the file's where they differ |

Planned week blocks and character identity decisions (links, dismissed suggestions, archived characters) are **not merged in this version**. When the file holds them, the preview and the result name them, and the screen says so in English and Norwegian. The export has no character roles section, and restock profiles are merged as settings.

The preview suggests the choice that adds what is new and changes nothing the workspace holds. The chosen entries are handed to the same builder a new-workspace import uses (`WorkspaceImportPlan.BuildInto`), as a reduced export plus a seed of what the workspace holds, so the same command validation applies.

### Rules

- A merge never removes anything from the workspace.
- The file must first pass everything a new-workspace import checks. A file that could not be imported on its own is never merged in part.
- A section cap is checked against the workspace's count plus the new entries. A section over its cap is refused; the rest can be merged by skipping it. Reputation goals, gear upgrade goals and pinned section sources are checked the same way against the file limits.
- An account's world buff timer log keeps 500 events and drops the oldest past that. The timers section is refused, and blocked in the preview with a warning, when any account's log plus its new events would go past 500.
- `WorkspaceExportMerged` is appended to the workspace stream with the file's fingerprint and, per chosen section, the entries the builder wrote and the entries it left out. The counts come from the builder, not from the comparison. For characters the count is the rows handed to the account importer; deal preferences do not count the thresholds when the workspace keeps its own.
- A merge that writes no entry is refused and records nothing, so the ledger only names files that wrote something.
- The `WorkspaceMergeLedger` read model keeps the last 500 files. A section merged with nothing left out is refused afterwards. A section that left entries out stays open and can be merged again; what was written the first time is then already there and is not written twice.
- Derived ids and account batch ids include the file's fingerprint and how many merges of that file wrote something before (`fingerprint#n`), plus the merged observed sections for a batch. Neither a later file nor a retry of the same file lands on the stream of an earlier entry or batch.
- Everything is one append: a refused merge records nothing.
- The account importer is given the workspace's confirmed identity links (ADR 0160), so observations of a linked alias in the file are recorded on the kept character, and other sections resolve that alias to the kept character.
- A new account goal is linked to goals the workspace already holds. One that measures a gold goal that is not in the workspace and not being added is left out with the existing warning.
- If a character in the workspace or in the file has no account alias, the characters section is blocked for that merge and a warning says so. The account importer would otherwise make a second character of it. Other sections can still be merged; entries for a character that cannot be matched are left out with the existing warnings.
- A demo workspace takes no merge.
- The request guard of ADR 0136 covers the two new commands, which live under the same route prefix.

### Read protection

The merge command's `Provide` is marked `[Unprotected]`, as `SaveProductionPlan` is: the workspace is read as the export describes it, with raw read-model reads that Chronicle read protection would otherwise reject. That read is an advisory snapshot. The append is guarded by the read models the pipeline injects: `WorkspaceContents`, `WorkspaceMergeLedger`, `GoalTree`, `GoldGoalBook` and `CollectionGoalBook`. Gold goals, collection goals and account goals are compared from those injected models, not from the advisory read. The command refuses a workspace that is missing or deleted before anything else. Characters, observations and settings are not guarded: a change to them between read and append can leave a duplicate entry or an older setting, and never removes anything.

### Deletion

A merge writes to the workspace stream and to streams the workspace already indexes or projects: characters, import batches, item info, drop targets, reminders, mail routing rules and watchlist entries. `DeleteWorkspace` already removes those, and the ledger is emptied by `WorkspaceDeleted`. No new stream kind is introduced, so deletion needs no new source.

## Consequences

- Two workspaces that name the same goal differently hold two goals after a merge. Rename one first, or archive one afterwards.
- A differing id-keyed entry cannot be taken from the file in v1.
- The preview is advisory; the merge compares again and can refuse what the preview showed if the workspace changed in between.
- Past 500 merged files the oldest is forgotten and its sections could be merged again. Its merge count starts over too, so such a merge derives the ids its first merge did; entries that are still in the workspace are matched as already there and are not written again.
- A merge cannot bring planned week blocks or identity decisions into a workspace.
- Item catalog rows the workspace already holds a newer observation of are handed over and not written; they are not counted as written or as left out.
- Imported settings keep the time the file gives them. Whether the Arc pipeline forwards `EventForEventSourceId.Occurred` is still unverified (see ADR 0136); if it does not, taken settings get the merge time.
