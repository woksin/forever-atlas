# ADR 0026: A production plan is advice to follow by hand

**Status:** Accepted for M3.

## Context

Spec §11.9 and §12.3 ask for craft or buy decisions, a production plan with transfers and a shopping list. Faction and mail rules are not verified for this game build, and the product does not automate play.

## Decision

`CraftCosting` finds the cheapest route bottom-up through the recipe graph: buy, use owned stock or craft the intermediate. It refuses cycles and does not use cooldown recipes as intermediates. `PlanProduction` picks a crafter who knows the recipe and meets the skill, uses owned stock after reserves, then lists craft steps, transfers and purchases. It reports new spend (unknown when any line is unpriced), the known part of the spend and the economic cost separately. A transfer between characters of different or unknown faction is marked as needing a check. Anything that prevents the plan is a blocker with its reason. Cooldowns are user-recorded only; a cooldown never recorded is unknown, not ready.

## Consequences

Nothing is bought, mailed or crafted by the application. The plan is one-shot: it is not stored, has no progress and is recomputed from current observations. Batch planning over shared cooldowns shows the best known use per cooldown, not a schedule.
