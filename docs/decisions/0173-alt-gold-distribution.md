# ADR 0173 — Alt gold distribution by character reserve

**Status:** Accepted for B-365. Not built, tested or run on this track.

## Context

The Ledger already shows imported gold history and progress towards gold goals. Today's cash reserve constrains workspace-wide planning; it does not say how much gold any individual character should keep. Roles describe a player's choices, not access to another character's gold.

## Decision

- Use a separate, optional reserve per character. Zero is an explicit reserve; unset means no comparison and no suggested transfers for that character. No reserve is inferred from roles, goals, or the workspace-wide cash reserve.
- `SetCharacterGoldReserve` checks that the character is active in the workspace and appends `CharacterGoldReserveSet` only when the value changes. The event stores integer copper, or null to clear the reserve. The input limit is for representation, not a game gold cap. The character document retains the reserve across imports, archive/restore and link/unlink. It does not follow a link to the kept character. Existing `WorkspaceItemRemoved` coverage removes the character document and its reserve.
- Ledger → Alt gold distribution uses the active roster's effective currency observations, including a pinned source. Show the amount, age and completeness. Surplus or shortfall requires both a reserve and a complete dated observation. Show open character-scoped gold goal needs separately; overlapping goals are not summed or treated as additional reserves.
- Allocate observed spare gold to observed shortfalls without spending any donor's reserve or allocating the same gold twice. Require matching known realm, region and faction. Characters without client-reported realm evidence are labelled and never suggested as donors or recipients, including after a workspace import without that evidence. Keep rulesets separate (missing rulesets match only other missing rulesets), and keep demo and real observations separate. Within each group, prioritize banker donors and crafter recipients, then larger spare/short amounts and stable character order. This is a manual suggestion based on snapshots, not verification of transfer eligibility; realm compatibility, current balances and fees must be checked in game. Atlas never sends gold, exports a transfer, or records it as a ledger transaction.
- Workspace schema version 2 gains an optional `characterGoldReserves` section. It includes explicit zero and reserves on retired entries included in the export. Import validates the rows, uses the existing character identity map, and warns and skips rows for unidentified characters. Older files need no reserve section.
