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
| World buff timer events | account alias + the whole event |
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

The preview suggests the choice that adds what is new and changes nothing the workspace holds. The chosen entries are handed to the same builder a new-workspace import uses (`WorkspaceImportPlan.BuildInto`), as a reduced export plus a seed of what the workspace holds, so the same command validation applies.

### Rules

- A merge never removes anything from the workspace.
- The file must first pass everything a new-workspace import checks. A file that could not be imported on its own is never merged in part.
- A section cap is checked against the workspace's count plus the new entries. A section over its cap is refused; the rest can be merged by skipping it.
- Derived ids of merged entries include the file's fingerprint, and account batches are named by fingerprint and merged sections, so a later file never lands on the stream of an earlier entry or batch.
- `WorkspaceExportMerged` is appended to the workspace stream with the file's fingerprint and the sections that recorded something. The `WorkspaceMergeLedger` read model keeps the last 500 files; the same section of the same file is refused afterwards. Everything is one append: a refused merge records nothing.
- A new account goal is linked to goals the workspace already holds. One that measures a gold goal that is not in the workspace and not being added is left out with the existing warning.
- If a character in the workspace or in the file has no account alias, the characters section is blocked for that merge and a warning says so. The account importer would otherwise make a second character of it. Other sections can still be merged; entries for a character that cannot be matched are left out with the existing warnings.
- A demo workspace takes no merge.
- The request guard of ADR 0136 covers the two new commands, which live under the same route prefix.

### Deletion

A merge writes to the workspace stream and to streams the workspace already indexes or projects: characters, import batches, item info, drop targets, reminders, mail routing rules and watchlist entries. `DeleteWorkspace` already removes those, and the ledger is emptied by `WorkspaceDeleted`. No new stream kind is introduced, so deletion needs no new source.

## Consequences

- Two workspaces that name the same goal differently hold two goals after a merge. Rename one first, or archive one afterwards.
- A differing id-keyed entry cannot be taken from the file in v1.
- The preview is advisory; the merge compares again and can refuse what the preview showed if the workspace changed in between.
- Past 500 merged files the oldest is forgotten and its sections could be merged again; fingerprint-salted ids mean this adds duplicates at worst and never overwrites.
- Imported settings keep the time the file gives them. Whether the Arc pipeline forwards `EventForEventSourceId.Occurred` is still unverified (see ADR 0136); if it does not, taken settings get the merge time.
