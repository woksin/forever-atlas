# 0286 — Group run prep MCP parity and ruleset filters

**Status:** Implemented, unverified. [B-486 and B-443](../product/BACKLOG.md) follow [ADR 0196](../decisions/0196-mcp-screen-coverage-parity.md), [ADR 0253](../decisions/0253-workspace-settings-thresholds-accessibility-staleness.md) and [ADR 0257](../decisions/0257-ruleset-scope.md).

## Decision

Complete the group run prep MCP twin as B-486, leaving B-401 with the workspace warning policy. Catalog 1.16.0 advertises `get_group_run_prep` as a read-only tool. It takes a character and optionally either a non-cancelled raid plan for that character or an exact, case-insensitive recorded lockout name. Omitting both gives general prep. A foreign character or plan is unavailable under the same read grant; no workspace selector or write path is added.

Use the same roster, lockout, cooldown, readiness, restock, equipment and money evidence as the screen. The workspace repair and enchant policy is returned, not overridden by the caller. Plan recording dates, checklist assignment references and timer references accompany the bounded observations. Unknown quantities and dates stay unknown; text is clipped and remains untrusted under [ADR 0080](../decisions/0080-h-advisor-trust-boundaries.md).

Expose the existing ruleset choices in Norwegian Bokmål and English on the Ledger and gold goals. “All rulesets” preserves the existing workspace view. A selected ruleset filters the Ledger statement and CSV by active character identity before totals and row limits, without changing reconciliation, internal transfers or duplicate detection. Rows without an attributable matching character remain in the unfiltered view. The separate Ledger panels retain their own scope; the unscoped vendor floor is not shown in a filtered statement. In gold goals, the selection filters the observed balance and character goals. Account-wide goals keep their meaning and are visible under “All rulesets.” No realm-name inference, new event or data migration is needed.

## Verification

Source specs cover registration, selected run evidence and refusal for a foreign character or plan. No build, specs, proxy generation, browser checks or live MCP protocol calls were run.
