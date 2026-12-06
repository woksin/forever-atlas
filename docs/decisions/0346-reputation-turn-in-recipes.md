# ADR 0346: Plan reputation hand-ins from private recipes and observed stock

**Status:** Implemented, unverified (B-549)

## Decision

- A non-demo workspace can keep one recipe per faction, up to 100. Enter a positive item ID or a plain item name (at most 120 characters); a name resolves only to a unique match in the workspace's observed item catalog. The item count and reputation gain are positive integers up to 100,000. No recipe table or demo entries are shipped.
- Enter the gain or choose two adjacent, comparable observations for the selected character. The player must confirm one hand-in and no other standing changes between the observations. Use the existing session-rate standing arithmetic; do not infer missing rank spans. Save the gain and the evidence times so history retention does not change the recipe.
- Show bags, bank and mail across active characters with observed quantities, coverage and ages. Estimate hand-ins from fresh usable stock through possibly usable observed stock, applying the existing transfer and mail rules. Other characters' mail remains visible but is not usable by the selected character. Missing stock observations are not an upper bound on actual stock. This is an estimate, not a reservation.
- Use the selected character's B-109 reputation goal and the existing shopping-list export. Offer a shopping quantity only with current standing and complete, current eligible stock and no uncertain eligible quantity. No action buys, mails, consumes or hands in items.
- Save and remove are workspace events. Undo checks the current recipe and capacity; erasure owns both events. An optional backup section preserves validated, unique recipes; merge only adds new factions under the destination book's consistency guard, never replacing a recipe.

## Verification

Build, proxy generation, specs, browser behavior, and verification with real standing and inventory imports remain outstanding.
