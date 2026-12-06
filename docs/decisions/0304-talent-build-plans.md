# ADR 0304: Plan talents from observed ranks

Status: Accepted, unverified (B-502).

## Decision

An active character can save up to 12 named builds and select one as the target. A build stores positive ranks with the tree, talent index, tier, column, names and rank limit carried by B-413 observations. New builds start from the latest observed allocation; additions and changed ranks must match that observation. Previously saved ranks can be retained or removed if the latest snapshot no longer identifies them. No third-party import string or game catalog is inferred, and the planner does not claim to validate prerequisites, tier unlocking or whether a plan is legal on Forever.

The character detail compares the target with the latest observation (including the character's linked observation sources). Only comparable rows contribute to missing/extra counts. Absent observed ranks are unknown, not zero; observed spent can be a lower bound because B-413 snapshots are partial. The level budget uses `max(0, level − 9)` and is labelled a Classic assumption. The respec calculator is an editable, session-local estimate in gold, calculated in copper: 1g on the first reset, 5g on the second, then +5g per reset up to 50g. It assumes no decay, does not infer reset history, and never records a transaction.

## History and backup

The character stream stores build saved, renamed, deleted and target set events. Deleting the target clears it. Recent changes can undo the latest plan edit by appending a compensation with the previous build and target, without changing observations. All plan events are workspace-owned and covered by erasure.

The optional `talentPlans` workspace backup section restores saved ranks and the target through the character identity map. It can restore a plan before a fresh observation is available. A merge adds whole plan sets only for characters without saved builds; it does not overwrite or combine existing sets or silently change their targets. The respec scenario is calculator input, not a saved build setting or a backup section.

## Verification

Fresh demo workspaces include a clearly synthetic talent observation for Demo Aster; create a build and change either sample rank to demonstrate the comparison. There is no verified Forever talent catalog or verified Forever respec schedule. Build, specs and browser behavior are unverified.
