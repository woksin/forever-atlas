# Milestone designs

Design documents for the milestones after the account bridge. They are written so an implementer can build each as ordered vertical slices. They describe intent; they are not evidence that anything is built. Implementation state is in [STATUS](../../STATUS.md).

Authority: [MASTER_SPEC](../../product/MASTER_SPEC.md) (§20 roadmap), [event model](../../architecture/event-model.md) and the [ADRs](../../decisions/). If a design here conflicts with an ADR, the ADR wins; record a new ADR to change it.

| Milestone | Document | Spec sections | Exit gate (§20) |
| --- | --- | --- | --- |
| M0-M1 | [event model](../../architecture/event-model.md) | §6-8, §10 | Foundation and account bridge |
| M2 Market terminal | not in this set (separate track) | §9, §11.5, §12.1 | Provider, history, depth, screener |
| M3 Workshop | not in this set (separate track) | §11.4, §11.7-11.9, §12.2-12.3 | Craft/vendor/DE comparison, skill optimizer |
| M4 Farming and agenda | not in this set (separate track) | §11.6, §11.10, §11.14, §12.4 | Sessions, ledger, timers and locks |
| M5 | [Today advisor](m5-today-advisor.md) | §11.2, §12.6, §13.4 | Real profile to actionable plan, safe export and reload |
| M6 | [Public alpha delivery](m6-public-alpha.md) | §14, §17, §19 | Release assets tested, status truthful |
| M7 | [Progression](m7-progression.md) | §11.11-11.13 | Build-specific factual data, role-aware recommendations |
| M8 | [Content and forecasting](m8-content-forecasting.md) | §11.15, §12.5 | Chronological evaluation, confidence, baseline |
| M9 | [AI and MCP](m9-ai-mcp.md) | §16 | Deterministic app unaffected, scoped tools, no leakage |
| M10 | [Complete guide](m10-complete-guide.md) | §11.16 and remainder | Measured coverage, verified sources |

Prioritized work across all milestones: [BACKLOG](../../product/BACKLOG.md).

## Conventions used in every design

- Slice names are `<Module>/<Feature>/<Slice>`, matching the existing layout (for example `Accounts/Import/Upload`). Module names for M2-M4 are assumed and must be reconciled with what those tracks merge.
- Events are past-tense facts with a bounded event source (character, workspace, goal, plan, recommendation). One event per observed section, not per item. Staleness and totals are computed at read time (ADR 0003).
- Observed, inferred, estimated, manual, community and AI facts stay distinct (§9.3). User completion is separate from observed completion.
- Live queries use Chronicle read models through `IReadModels.Observe<T>`; flat snapshot queries use the read-only EF context (ADR 0004). `Observe<T>` does not page, so it is for small sets; market-scale data uses analytical SQLite with paging.
- Restricted provider data and anything that needs per-person erasure stays out of the append-only event store (ADR 0001, §17).
- Acceptance criteria reference the §18.1 matrix (A01-A30). Rows A31 and above are proposed additions with reserved ranges: M5 A31-A35, M6 A36-A39, M7 A40-A44, M8 A45-A50, M9 A51-A58, M10 A59-A66. Merge them into the matrix when each slice ships.
- Every slice carries Given/When/Then specs, a replay or idempotency check where events are involved, and a demo fixture flagged as demo.

## Cross-milestone dependencies

| Needs | From | For |
| --- | --- | --- |
| `IActivityCandidateSource`, `ActivityKey`, claim keys | M5 | M7 progression candidates, M8 content-aware flags, M10 goals |
| Catalog versions and provenance columns | M7 (minimum), M8 | M7, M8, M10 |
| Evidence references and retention deadline | M2 source policy, M5 evidence | M5, M8 forecasts, M9 |
| Device pairing, deletion procedure | M6 | M9 conversation deletion, M10 community destinations |
| Tool layer over read models | M9 | MCP catalog; tools register as modules appear |
| Import sections (quests, reputation, collections, advice) | M1 import path | M5 (advice), M7, M10, plus addon changes |
