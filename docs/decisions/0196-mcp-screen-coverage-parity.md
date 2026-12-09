# 0196 — MCP screen coverage parity

**Status:** Accepted for B-394. Build, generated proxies, specs and protocol behavior are unverified.

## Decision

Catalog 1.8 added read-only twins for these screens; later additions are marked below. Each uses the screen's query or shared derivation, not a second calculation.

| Screen | Tool | Evidence and limits |
| --- | --- | --- |
| Lockout matrix | `get_lockout_matrix` | The weekly matrix supplies roster, sparse cells and last-hour observed entry counts. An absent cell is unknown, not unsaved. Cell dates and reset estimates retain their original observation or manual-record basis. |
| Idle cooldowns | `get_idle_cooldowns` | The idle overview supplies timer and unique recipe evidence and, where available, the gross per-craft range using a workspace vendor floor. The browser can use a selected market's auction reference; MCP never reads it. Readiness is not a count of missed crafts or evidence of lost earnings. |
| Alt gold distribution | `get_alt_gold_distribution` | The distribution overview supplies observed balances, stated reserves, stated alt goals and suggested manual transfers. Suggestions are not executed; undated reserves stay undated. |
| Goal tree gaps | `get_goal_tree_gaps` | The goal tree supplies open/unknown goals with progress, shortfall, dependencies and next steps. Partial evidence can bound the gap without establishing it. |
| Alt leveling queue | `get_alt_leveling_queue` | The saved queue supplies ordered characters and the same target and extrapolated played/calendar ranges as the screen. Scaling the observed pace to the target now happens server-side. The ages describe the samples that were actually used; the estimate assumes no rested XP. |
| Restock gaps | `get_restock_gaps` | The restock overview calls `EffectiveRestock` for personal and inherited B-381 targets and identifies the winning profile or template per item, alongside bag/bank and depletion-window evidence. Unknown stock is not empty. |
| Activity yield | `get_activity_yield` | The activity comparison supplies observed ranges for the screen's 7-, 30- and 90-day windows. Farm rates use measured active time and counted realized cash; unfinished, unmeasured and unsupported activities do not acquire rates. |
| Ledger GDKP (Catalog 1.12.0, [ADR 0208](0208-manual-gdkp-ledger.md)) | `get_gdkp_ledger` | The ledger supplies the player's own recorded payments and payouts and totals by regional reset week. Entries without a known rule have a separate week-not-placed total. Both lists are paged. Raid dates are not observed timestamps, and totals are not observed balance changes. |

The tools use the same `Read` gate as [B-386](0183-mcp-hygiene-reads.md) and retain [ADR 0080](0080-h-advisor-trust-boundaries.md): the bearer grant identifies the workspace; there is no workspace argument or write path. Use the existing deadline, validation, grant-salted audit hash and 20-row pages. Each row has a reference ID and knowledge state. Clip text and fence it under `untrustedObservations`, `untrustedDetails` and `untrustedSources`. Evidence labels, oldest/newest timestamps and their ages use the `explain_figure` format. Null means undated or unsupported, not zero. No events or persisted read models are added.

## Original deferrals

- **Login route** (since implemented by [ADR 0203](0203-today-login-route-mcp.md)): The React route composed separate live roster, agenda, storage, auction/relist and Today advice queries, tracked unavailable sources, then ranked stops and fit a time budget. Porting just the ranking would change what qualifies as evidence, so the deferral required moving source composition and planning together.
- **Group run prep** (since implemented as B-486 by [ADR 0286](../adr/0286-group-run-prep-and-ruleset-filters.md)): The card joins the selected character/run with raid assignments, lockouts, restock, equipment and money. Equipment warnings use browser-local thresholds. A read only of the existing server checklists would omit parts of the card; first move the composition server-side and define how a tool selects a run and gets an explicit threshold policy.

The original parity spec inventoried the nine B-394 screens and recorded deferrals. With both deferrals implemented, it now checks that all nine twins are available and workspace-bound.
