# ADR 0344: Estimate the rested XP bank from observed offline intervals

B-543 · Implemented, unverified

## Observation

Classic rested XP is distinct from the Forever Well Rested rank (B-321) and rested XP attributed to a kill (B-417). Addon 0.2.20 reuses the optional `playedTime` v1 section, including `GetXPExhaustion()`, `UnitXPMax()` and the snapshot timestamp. It adds optional `isResting` at logout and `initialLogin` on the first world entry. A zone departure is buffered, not treated as a logout. UI reloads and unclassified logins do not qualify as offline evidence. A nil or unsupported read is unknown, not zero or false.

The SavedVariables root and section versions stay at 1. Invalid optional rested readings are ignored in both SavedVariables normalization and JSON decoding. The existing cap of 200 addon snapshots, shared byte budget, retention and clear rules apply. `played-time-observed` already carries workspace ownership, is indexed by `WorkspaceSourceIndex`, and is exported in the private workspace backup. `CharacterPlayedTime` deduplicates snapshots and is cleared by `WorkspaceItemRemoved`. Older snapshots need no migration; they lack the flags needed to train this estimate.

## Estimate and advice

Progression → Leveling compares active characters in the workspace. A qualifying pair is a consecutive recorded logout and initial login at least 30 minutes apart, with the same level, XP bar size and XP position, known rested readings, and no decrease in the bank. Each forecast uses one character log, at the latest logout's level, bar size and resting status. Linked aliases can supply the latest log, but are not stitched together to make pairs.

After at least three usable off-cap pairs, the slowest and fastest observed gains per hour give the range if logging in now, assuming the character has stayed offline. Without cap evidence, the range does not extrapolate past the longest observed interval. An inferred cap requires a pair reaching the highest bank and a later pair holding that value, with no higher comparable reading. Pairs finishing at the inferred cap are not used to estimate gain rates. A lower estimate reaching the cap means likely full; exceeding it before clamping means the character likely missed some gain. These are heuristics, not bundled rates, a server formula or certainty about the cap.

The next-hour suggestion prioritizes alts likely missing gain, then likely full alts, then the largest lower estimate of available rested XP. It does not predict earned XP or change the leveling queue. The demo uses fictional samples; no normal roster is seeded. Atlas does not log in, travel, or perform any in-game action for this advice.

## Verification pending

Forever's read APIs (including nil and boolean semantics), world-entry flags and logout event ordering are unverified. Also pending: generated proxies, build, import and replay compatibility checks, and browser verification of the workspace-scoped panel.
