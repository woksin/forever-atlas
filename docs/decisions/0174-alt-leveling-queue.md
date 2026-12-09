# ADR 0174 — Player-ordered alt leveling queue

## Status

Accepted for the B-368 manual queue. Not built, tested or run on this track.

## Decision

- Progression → Leveling shows one queue per workspace, independent of the character selected elsewhere on the page. The player adds, moves and removes active characters and saves the complete order. The position means player priority, not an automatic rank. [Character roles](0169-character-roles.md) neither select nor disqualify an entry. No profession ranking, Today integration or automated in-game actions.
- `SetLevelingQueueOrder` appends `LevelingQueueOrderSet` (`leveling-queue-order-set`) to the workspace stream. Its payload is the ordered character IDs; an empty list clears the queue. Repeating the saved order appends nothing. The command requires an active workspace and distinct active members of that workspace, with workspace and roster reads protected for the append.
- By [ADR 0160](0160-character-identity-links-and-archive.md), archived and linked-away entries are hidden, never transferred to another character. A restored or unlinked entry reappears in its former position if the player has not replaced the saved order in the meantime. Saving replaces the order with the selected active entries. `WorkspaceDeleted` removes the order projection on the workspace stream; there are no separate queue-item streams. Workspace export/import is unchanged and does not carry the queue.
- The live view reuses the [ADR 0156](0156-leveling-eta.md) ETA rules: highest positive retained level, two independent sample-gated ranges, the verified cap when applicable and the next level as the fallback target when the observed level exceeds the cap. Level age comes from the newest evidence for that specific level, not from the time of the latest import. Played time is the latest retained total `/played` reading with its observation age, never a session estimate. Unknown facts stay unknown. No new observations, math assumptions or fixtures are introduced.

## Rested XP blocker

Rows show **Rested XP: not recorded**. There is no verified recording of rested XP by the addon on WoW Forever. Before using it, verify in that client that the addon can observe and export the rested-XP value with provenance and distinguish a recorded zero from an unavailable reading. Do not infer rested XP from logout age, an XP bar, or the leveling pace. This decision adds no addon fields or import events for it.
