# 0206 — Derive client change notices from dated captures

**Status:** Accepted for B-430. Not built or run.

## Context

The 20 November blank-realm change looked like lost data or extra characters in some addons. A layout refusal ([ADR 0192](0192-adapter-layout-drift.md)) tells us that a file could not be read, not that a value disappeared from a valid capture. The roster retains context and can combine explicitly linked identities, so it is not a history of what the client reported.

## Decision

- Use the existing `CharacterObserved` and `ClientBuildObserved` events and Forever Atlas addon import receipts. Compare by the original observer's workspace-scoped character ID, independent of the reported realm. As with [build change markers](0198-build-change-markers.md), use only active non-demo observers; never promote an observation routed from a linked-away alias to the kept observer. Do not compare third-party exports or keep a new timeline, persisted read model or event.
- Compare whether the raw `clientBuild.realm` field was reported in each dated probe. The presence of a usable `clientBuild` capture, which has attempted the realm read since its first version, is stronger evidence of support than the version on a later export of the same file. A missing or unknown probe (including in old exports) cannot establish a loss; use the character observation date for the withheld comparison when available. Compare by observation time, never by import order. Repeated exports do not move the date and contradictory probe reports at the same instant are unknown.
- A dated capture reporting a realm establishes the baseline. Show the first dated probe not reporting a realm after the last good one, while the latest probe still supports the finding. Withhold the comparison if the latest evidence is unknown, and clear the notice when a newer probe reports a realm again. An observer whose usable probes never reported a realm does not establish a change.
- Show the evidence in the Data-quality inbox, addon compatibility and account upload, and alongside adapter drift findings. Connector output uses the same workspace read, best-effort and outside diagnostic exports. MCP `list_data_gaps` uses the same inbox read, marking withheld comparisons unknown, under the existing grant, paging and untrusted-text rules of [ADR 0196](0196-mcp-screen-coverage-parity.md).

## Consequences

A notice dates the first affected observation we have, not the actual patch, and cannot distinguish an API change from other reasons for a missing realm report. It does not merge characters, remove observations or change totals; possible duplicate identities still require review. This first notice covers realm reporting only. New fields need evidence that their capture attempted to report the field before absence can be interpreted.
