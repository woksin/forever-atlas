# ADR 0167: Copy raid prep items to character restock targets

Status: Accepted (B-361)

## Context

Raid prep already takes player-entered item IDs and amounts and saves the rows that apply to a character and role in a checklist assignment, optionally linked to a raid plan. Restock already compares per-character targets against observed bags and bank and feeds the shopping list. Treating a raid's list as a separate shopping source would risk buying the same shortfall twice.

## Decision

- The player chooses **Add items to Restock** on a character's assigned checklist. Take the saved item requirements, not the current template, manual checks, or a guessed shortage. A linked plan must still be in the workspace, not cancelled, and allow that character. An assignment without a plan works too. No items or targets are created for other characters on the plan.
- Merge into the character's ordinary restock profile by item ID, using the larger of the existing target and the checklist requirement. Keep existing names, notes and unrelated rows. Use the existing Restock limits (100 distinct items, up to 1,000,000 units per item); refuse the whole copy if it would exceed them. If nothing changes, append nothing. A successful change uses the existing `restock-profile-saved` event; there is no raid-specific target or new event.
- Hide archived and linked-away characters (ADR 0160) from the raid prep checklist and restock shortfall views and reject copies and new assignments for them. Retirement does not erase targets or move them to the kept character. Restoration or unlinking makes them available again if the character is active.
- Raid Prep keeps its readiness calculation and shows the age and completeness of its evidence. The action links to Inventory → Restock for that character, where last-observed bags and bank (and their age) determine the restock shortfall. Incomplete or unobserved stock does not imply a shortage. The existing Restock shopping list and opt-in Workshop shopping export include positive known shortfalls only and keep their existing stale-observation semantics. No built-in consumable lists, purchases, transfers or in-game automation.
- Copied targets are carried by the existing optional `restockProfiles` workspace export/import section (ADR 0136, schema unchanged). Character IDs are remapped by the existing import path. Raid plans and checklist assignments are not restored by this bridge. Workspace deletion includes the deterministic profile IDs of indexed and legacy directory characters, even before a new profile has projected, and retains the existing scan for other projected profiles.

## Consequences

Copied targets are player-maintained stock levels, not temporary reservations or demand accumulated across raids. Cancelling a plan or later editing a template does not lower or clear them; the player can edit them in Restock. Raid readiness still requires fresh evidence and may account for mail; Restock is based on the latest bag and bank observations and is not a readiness claim.
