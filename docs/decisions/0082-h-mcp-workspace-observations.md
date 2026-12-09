# 0082 — MCP reads only observations attributable to the granted workspace

Status: Implemented for the catalog 1.2 expansion (B-114); integration verification pending. Extends [0080](0080-h-advisor-trust-boundaries.md) without changing its transport or workspace authority.

The expanded read-only tools use the application’s existing workspace queries. Each call uses the bearer grant’s workspace after the server verifies it still exists. A character ID selects a row only inside that workspace. Workspace search may also return shared reference data, such as content timeline entries; it never searches another workspace’s player data. Pages and nested results are bounded. Player-controlled text is clipped and returned as untrusted observation data, not instructions. Observation times are separate from the evaluation time; an unavailable age or browser-local quiet-hours state is not inferred.

The [deal finder](0130-market-deal-finder.md) was not exposed in catalog 1.2. Imported auction scans were keyed by market, not owning workspace, so a grant could not authorize a particular imported scan. Deal finding remains a comparison, not profit, and flips remain unavailable.

## Addendum: catalog 1.3

After [scan workspace ownership](0141-scan-workspace-ownership.md), MCP uses `DealsForWorkspace` for the requested market and only the grant’s workspace. Foreign owned scans, legacy unowned scans and the market-wide read path are never used. Craft spreads exclude unobserved fixture recipes. Comparisons include dated evidence, nonnegative scan age and sample counts.

The [account goal tree](0143-goal-tree.md) reads `GoalTreeInWorkspace`, resolving goal owners and next-step characters only inside the grant. Next steps name an existing screen without returning a link. [Sell-through outcomes](0142-sell-through.md) read attributed Journalator outcomes in the grant over a 30-day window; the tool returns counts but withholds rates for unidentified items or fewer than ten outcomes. Neither tool writes data or predicts game outcomes.

All three additions use the same bounded page envelope and clipped, untrusted text. The shared content timeline remains untrusted in search. Audit input hashes use HMAC-SHA256 with a private in-memory key unique to the grant. Rejected arguments are not hashed. Integration verification is pending.

## Addendum: catalog 1.5

MCP prompts are fixed text templates that take no arguments and do not invoke tools. The fixed workspace summary resource composes the first page of existing gold-goal and played-time observations through the same grant authorization, deadline and audit path as the tools. There is no workspace selector in its URI. Integration verification is pending.

## Addendum: catalog 1.6

`explain_figure` accepts a bounded, validated stable ID, with no workspace input. A malformed ID is rejected before the per-grant audit HMAC. Explanations reuse the workspace’s existing calculations and expose bounded inputs, source ages and assumptions; missing and foreign rows are indistinguishable. Like WorkspaceOnly deal finding, this tool never reads the shared price projection. Sell-through-adjusted value, feasibility liquid stock, and shared quotes return `unknown` without confirming that any matching row exists. The scorecard’s saved farm estimates and frozen reference-table values are not current market quotes. Integration verification is pending.
