# ADR 0308: Use observed recipe difficulty at the current skill

Status: Accepted, unverified (B-508).

## Observation and ownership

The addon reuses the read-only legacy Trade Skill and Craft window scans. It records only recognized recipe difficulty colors from the player's own open window, never a linked, guild or NPC recipe list. A Trade Skill scan needs a usable linked-window check; a Craft scan needs a reported skill line. No recipe is selected, learned or crafted. The APIs and return shapes are unverified on WoW Forever.

The optional version 1 `recipeBands` SavedVariables section is always partial. Each scan has a profession key, skill, time, build if known and up to 320 readings keyed by recipe ID or the same name fallback as the recipe book. Keep up to eight professions per character. Empty or unavailable scans do not assert an empty book. Older files lack this section and import as before.

Import accepts the section only for the exact source character from the Forever Atlas addon or a workspace backup, not for a routed identity alias. `recipe-difficulty-bands-observed` is workspace-owned and the read model keeps the newest nonempty scan per profession. The event and read model participate in workspace erasure; workspace backup round-trips the section. A scan alone is not a recipe definition: the planner still needs matching known recipe evidence and cost inputs.

## Planner

Use a matching scan only for the selected character, profession and exact current skill. Ignore future or older-than-seven-day scans and known build mismatches. If duplicate readings disagree, fall back rather than picking an arbitrary color. An observed grey overrides a catalog estimate at that skill.

A color describes difficulty, not an observed probability. For the current point only, use planning assumptions of 100% orange, 75% yellow, 25% green and 0% grey. Never infer a future threshold from one reading. Later points and unmatched rows use labelled catalog estimates where available; a unique existing catalog alias can supply estimated thresholds for a matched observed recipe, but not its costs or quantities. Otherwise stop where the data runs out. The Workshop distinguishes observed bands (Forever API unverified) from catalog estimates and labels chances as estimates.

## Verification

No builds or tests were run. Verify the legacy APIs on Forever, workspace import/backup/erasure, generated Arc proxies and the planner in the browser.
