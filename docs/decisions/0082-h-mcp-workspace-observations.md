# 0082 — MCP reads only observations attributable to the granted workspace

Status: Implemented for the catalog 1.2 expansion (B-114); integration verification pending. Extends [0080](0080-h-advisor-trust-boundaries.md) without changing its transport or workspace authority.

The expanded read-only tools use the application’s existing workspace queries. Each call uses the bearer grant’s workspace after the server verifies it still exists. A character ID selects a row only inside that workspace. Workspace search may also return shared reference data, such as content timeline entries; it never searches another workspace’s player data. Pages and nested results are bounded. Player-controlled text is clipped and returned as untrusted observation data, not instructions. Observation times are separate from the evaluation time; an unavailable age or browser-local quiet-hours state is not inferred.

The [deal finder](0130-market-deal-finder.md) is not exposed. Imported auction scans are keyed by market, not owning workspace, so a grant cannot authorize a particular imported scan. Scan workspace ownership must be established before exposing those comparisons. Deal finding remains a comparison, not profit, and flips remain unavailable.
