# 0104 — Prefer recipes observed in the player's client

**Status:** Accepted for B-318; Forever API behavior and integration build not yet verified.

## Decision

Scan the player's open Classic Trade Skill or Craft window; retain the modern API path when available. The export stays opt-in through the existing professions category. Scans are partial: a missing window, row, item link, quantity, or cooldown is not evidence that it does not exist. No item-name catalog or third-party recipe database is introduced.

Track recipe knowledge per workspace, character, profession, and client spell/recipe ID (or normalized recipe name when no ID is exposed). The workspace catalog is the union of those positive observations, showing who observed each recipe and when. The latest observation supplies recipe facts; missing fields are not backfilled with invented numbers. Older scans cannot replace newer ones. A row omitted by a later partial scan does not unlearn it. A name-only row cannot reliably be reconciled if its name changes or a later client supplies an ID. Classic profession names and recipe texts may differ by locale.

In Professions and Workshop show each recipe as **Observed** or **Synthetic**. Keep `SyntheticCatalog` for demo and uncovered recipes. When a fixture and exactly one observed recipe share a recognized profession and output item ID, prefer the observed row and resolve existing fixture plan IDs to it. Keep ambiguous matches separate. The four fixture professions are matched to their English Classic names; other localized names and modern skill-line keys are not translated. Observed IDs used by the planner are deterministic, separate from fixture IDs, and ambiguous IDs are not resolved by guessing.

For observed recipes, use the observed minimum output for estimates; refuse production plans when output or reagent quantities/IDs are incomplete. The observed difficulty is specific to that character and scan time and does not establish skill-up thresholds for the skill path optimizer. Only a reported cooldown becomes an addon-sourced absolute ready time per character and recipe. An explicit zero is recorded but does not alone establish a recurring cooldown. Neither duration nor a shared cooldown group is inferred; fixture durations and prices remain labelled as such. A missing time is not confirmation the recipe is ready.
