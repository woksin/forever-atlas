# ADR 0242 — Opportunity checklist addon export (MR-M5 / B-464)

**Status:** Accepted; runtime verification pending.

## Decision

Opportunity plans record intentions and existing stock allocations, not orders or purchase limits ([ADR 0239](0239-opportunity-plan-intentions-and-allocations.md)). The checklist uses the adopted candidate's acquisition units and marginal ask for a manual check. The app re-resolves the exact adopted candidate version in the selected character's market and verifies the saved evidence against it. Closed, expired, demo, fixture and unverifiable plans are omitted. The export contains at most 20 lines, newest adoption first, with a stable plan ID tie-breaker. The plan schema does not change. Summary-only own scans do not establish an acquisition and cannot produce a checklist line.

The version 1 `opportunity-checklist.json` uses the existing addon export envelope (`schema`, `generatedAt`, `expiresAt`, `scope`, `items`). Scope binds the workspace, account alias, character key and client build. A line carries the plan ID, item ID, acquisition units, expiry and a band for the age of the oldest contributing observation at export (under an hour, 1–24 hours, or a day or more). The cache expires after six hours; each line expires at the earlier of the plan and cache expiry. An empty export clears a previously installed checklist.

## Price and source rights

`maxUnitPrice` is optional. It stores the marginal ask as exact total copper and units, avoiding rounding whole-stack asks into a different price ceiling. The app sends it only if every contributing source permits export through `SourceRights.CanExport`, or if the candidate's verified evidence comes solely from locally imported own observations (the player's Forever Atlas addon, including own mail, or a registered own scan). This exception returns the user's own data to their own addon on the same machine, through a direct-loopback same-origin export. It does not grant redistribution or persistence rights and does not modify `SourceRights`. Mixed own and restricted evidence does not qualify. Without an exportable price, the other line fields remain and the addon says **Price: see app**. No source names, snapshot IDs, raw market data, or notes travel in the checklist.

## Delivery and verification

Download for an imported Forever character from Opportunity plans. Set `opportunityChecklistInputRoot` to the local download directory and `opportunityChecklistScope` to the matching workspace/account/character/build scope with market `opportunity-checklist`. Run `write-opportunity-checklist --from opportunity-checklist.json` in the Connector, or register that local input under `opportunity-checklist` for cache refresh. The Connector validates the envelope and lines, escapes Lua strings, and writes `Generated/OpportunityChecklist.lua` into the selected addon directory. Release packaging accepts only the empty shipped stub.

After a manual reload, open **Shopping** in the addon. The section is display-only: no auction-house API calls, buy buttons, execution or automation. Check in the real Forever client that a scoped checklist loads, a withheld price shows the app fallback, an expired line disappears even while the panel remains open, and missing or wrong-scope files do not show advice. Real-client verification is pending.
