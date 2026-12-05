# 0215 — Observe spec and talent points without suggesting roles

**Status:** Accepted for B-413. Forever client behavior remains unverified pending B-007.

## Context

An alt's last reported spec or loadout and talent point split are useful context before a group run, but the client can omit either. [Character roles](0169-character-roles.md) are Main, Banker, Crafter and Farmer: player-assigned economic roles, not combat roles.

## Decision

Drop the original role-suggestion requirement from B-413. Never map, pre-fill or change a roster role from a spec or point split; neither establishes an economic role. The snapshot also does not score gear, suggest talents or estimate readiness.

Use guarded client reads during login and talent or spec updates. Prefer the active loadout name when the client reports it, otherwise the active spec name. Read points directly from reported talent tabs in client order. Do not infer a spec name from the dominant tree, sum individual ranks to fill gaps, or substitute zeros for missing points. Save the partial, explicitly unverified reading and its capture time only when a name or at least one count was reported. No observation is not evidence of no talents.

The optional `specSnapshot` section imports from SavedVariables and travels with character observations in workspace exports. Account import, workspace restore and merge use the same identity routing and change rule: append `CharacterSpecObserved` for the first reading or for a strictly newer reading with a different name or point split. The protected workspace import index records the retained readings alongside the existing batch index. Older and equal-time readings do not replace it; timestamp-only refreshes do not append spec events. The read model preserves the date of the retained reading, not the last login or import date.

Character detail and Group run prep (including its copy/print summary) show that dated reading as unverified. Absent fields or readings stay unknown. No new MCP tool or catalog change.

## Consequences

Players get context, not a recommendation or confirmation that the reading still applies. Missing APIs and unrecognized response shapes can leave some or all data unknown. B-007 must verify which API signatures and events the Forever client actually supports. No talent tables, gear scores or stat weights ship with this slice.
