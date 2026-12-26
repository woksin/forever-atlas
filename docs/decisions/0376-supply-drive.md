# ADR 0376: One supply drive book per workspace, with separate promises and hand-ins

Status: Implemented (B-651). The page has not been checked in a browser yet.

## Context

A group collects consumables and materials before a raid. The player needs one list that shows what is promised, what is handed in and what is still missing, without storing who the members are in history.

## Decision

- All events are on the workspace source with one reduced book per workspace, as for loot rules.
- Events and backups hold ids, item ids, amounts, the date and the drive name, never a member label. The page warns against typing people's names in the drive name.
- Backups hold the live entries only.
- Each promise and hand-in is its own entry with its own id, so a retry cannot count twice and one mistake can be corrected alone.
- A hand-in reduces that member's own open promise, in recorded order. No link between the two is chosen.
- "Still need" leaves out promised amounts, because the copied list asks for what nobody has offered.
- An amount on a line can be changed. A line can be removed only when it has no live entries.
- A closed drive is not reopened. There is no Recent changes undo.
- Own stock counts bags and bank only. Unknown stock is unknown, never zero.

## Consequences

Two edits at the same moment may ask one of them to retry. After a restore, members read "Forgotten member", as for loot rules: totals stay right, but the people must be added again and old entries are not linked to them. Bound items count as own stock although they cannot be handed over.
