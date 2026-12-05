# ADR 0061: Workspace raid prep assignments and observed readiness

**Status:** Accepted. Source only; build and runtime behavior are unverified.

## Context

Raid plans own scheduling, participants and existing fixture-based prep acknowledgements. Inventory imports own per-character observations, which can be missing, partial or old. A player needs their own reusable checklist without changing either source of record or treating fixture data as game requirements.

## Decision

- Store `raid-prep-template-saved`, `raid-prep-assigned` and `raid-prep-manual-item-changed` on the **workspace ID** event source. `RaidPrepBook` reduces all three on that key and clears its contents on `workspace-deleted`. Template and assignment IDs identify entries in the book, not event sources. No prep event is appended to a raid plan or a character.
- At assignment, apply optional character and role filters (both must match if present; roles are trimmed, case-insensitive, player-entered labels). Sum applicable requirements with the same item ID. Pin the resulting item rows and manual labels to the assignment so editing a template cannot rewrite an existing checklist or move a manual tick. A linked plan must be active, in the same workspace and include the character if its roster is specified. The append guards its workspace and character reads and, when linking, the raid-plan read. A duplicate assignment is refused without clearing any checks.
- Quantities, requirements and manual text are player-entered. Display names may be entered or use the existing, labelled Atlas fixture label or `Item #ID`. No consumables, role roster, resistance values or checklist templates are seeded.
- Compute readiness rather than persisting it. Show per-location quantity, age and completeness from the character's latest bag, bank and mail observations. A positive partial observation is evidence for the quantity it reports; an unobserved item in a partial section is not zero. Use Inventory's seven-day freshness rule. Fresh bags and bank can satisfy a row; fresh mail is shown as stock to collect, not ready stock. Locations can have different observation times. Equipped, auctioned, reserved or other-character stock is not allocated: prep only counts observed bags and bank, without subtracting Workshop reserves or estimating transfers.
- Copy a confirmed shortage only if all three sections are fresh and complete, allowing for the amount last observed in mail; the player still needs to collect or verify mail in game. Use Workshop's plain-text shopping format, with the item ID for disambiguation. Workshop has no persisted shopping-list command and its production plan is unchanged.
- Agenda/week shows ready checklist rows out of total assigned rows for a linked plan, not roster attendance or overall raid readiness. Today shows a separate signal for incomplete upcoming linked plans without changing its advisor or ranking. Both compose through a supplemental Chronicle query and omit cancelled plans. Checklist counts are independent per assignment, not a reservation across checklists.
