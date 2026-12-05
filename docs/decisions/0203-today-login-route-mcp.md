# 0203 — Share the Today login route with local MCP

**Status:** Implemented for B-400; build, generated proxy and protocol behavior are unverified.

## Decision

Today and `get_login_route` use the same workspace-scoped Arc query. It observes the active roster, agenda timers, reminders, mailbox and equipment, bag capacity and retained auctions, and recomputes Today advice. Auction reasons use the relist worklist's scheduled-end rule without reading the worklist's unrelated outcome bands. A failed source is named separately from a successful empty source. Advice failure leaves the time budget unknown. No events or stored projections are added.

The server chooses and ranks reasons, calculates evidence bounds and ages, estimates the switch and first chore, and fits stops against the saved Today session budget using the high end of each estimate. A stop that does not fit does not consume time, and verify-only stops are not budgeted. A passed auction end or timer estimate is not proof of a game outcome. The browser only localizes the returned reasons and renders their links and flags.

The browser supplies its selected market and device-local repair threshold. MCP accepts those as explicit inputs so a caller can reproduce the screen's settings; it defaults to the default price book and a 25% repair threshold. The workspace comes only from the validated local read grant. The tool returns bounded pages of stops and reasons and clips untrusted labels; manually entered labels and Today titles flagged as player text are not exported. It exposes no provider records, prompt, command or game action. Group run prep remains deferred under [ADR 0196](0196-mcp-screen-coverage-parity.md).

## Verification

The planner comparison spec is deferred. No builds, tests or runtime checks were run for this change.
