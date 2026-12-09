# ADR 0028: Save production plan snapshots and track manual progress

**Status:** Accepted. Extends [ADR 0026](0026-b-production-plan-is-advice.md); production is still advice to follow by hand.

## Context

A one-shot plan changes as imports, reserves, professions and prices change. A checklist needs stable steps. Observing a reagent in bags or bank does not prove who obtained it or whether it was acquired for this plan.

## Decision

Use a server-generated `PlanId` event source for `PlanSaved`, `PlanRenamed`, `PlanRecomputed`, `PlanStepCompleted`, `PlanStepUncompleted` and `PlanArchived`. `PlanSaved` stores the workspace, name and the server-computed snapshot: recipe and output, requested crafts, market, crafter preference and resolved crafter, craft steps, transfers, purchases, reagent requirements, costs, blockers and synthetic catalog version. `SavedPlan` is keyed by `PlanId` and listed by workspace. Saving also appends `WorkspaceProductionPlanIndexed` to the `WorkspaceId` source in the same command; workspace deletion fans out `WorkspaceItemRemoved` to those IDs, including archived plans, and the reducer removes their read models.

Preview uses the same computation as save or replacement. The command rebuilds the candidate and appends only if its fingerprint matches the preview. Data changing between preview and apply requires another preview; the client cannot submit altered steps. Each replacement gets a new revision and resets the checklist after the user sees the diff. Ticks identify a saved revision and an index in its purchase, transfer, then craft sequence. A repeat tick or identical replacement does not append anything. If automatic crafter selection was used, recomputation can pick another crafter; an explicit choice remains pinned.

Progress counts only manual checks. Show saved blockers separately from current observed bags/bank quantities, including stale holdings. Absence of a positive observation is not proof of absence. Shopping exports use the saved purchase rows, including checked rows, and retain the synthetic catalog and unverified Auctionator format warnings.

## Consequences

Imports and price changes do not rewrite saved plans or checks. The user can inspect a blocked candidate before replacement. Archived plans remain readable, but not editable. Workspace deletion removes projected plans, not their historical events, following the existing retention model.

There is no per-plan reserve: the current workspace/item reserve has one quantity and earmark. Adding a plan reference there would overwrite or conflate manual and other plan reservations. A separate allocation model is needed; saving, archiving and ticking a plan do not modify inventory or reserves.
