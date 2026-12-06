# ADR 0305: Deal watch reports passive signals from imported scan summaries

- Status: Implemented, unverified
- Context: B-501; ADR 0130 (deal finder), ADR 0141 (workspace ownership of scans), B-366 (selling fees), and ADR 0296 (posting rules).

## Decision

- **Market → Deals → Deal watch** is a manual checklist. It never buys, bids, starts or schedules a scan, hooks the addon, exports to the Connector, sends notifications, or claims a price is still available. Checking a row is local to the open checklist, not a purchase record.
- Buy rules are per workspace. Use the same item > subclass > class > default precedence as posting rules; an overriding rule without usable evidence does not fall back to a broader rule. A ceiling is inclusive, per unit, and is fixed copper or a percentage of the labelled median ask in the same scan or the earlier typical price from the same source. The earlier typical price uses Deals' historical basis and excludes the ask's own observation. Optional purpose links open Goals, Inventory Restock or Workshop.
- Use existing player-imported, market-scoped summaries only (and clearly labelled fixture data in the demo market). Prefer the newest dated own-source ask, falling back to file-time evidence marked stale. A rule based on scan median requires a source that supplies a median. Use the Deal finder scan-age limit to label old signals, but do not hide them. Fresh signals rank before stale, then by copper per unit below the rule ceiling.
- Auctionator and AHDB cannot establish an individual buyout stack size. Keep their price signals but explicitly ask the player to verify the minimum quantity. For the already-supported Classic Era Auctioneer format, the existing parser can also retain the largest single stack observed at the reported minimum for that item and scan time; do not add stacks together or retain listing rows. A known stack below the minimum does not produce a signal. Previously imported summaries won't have this extra quantity until reimported. Listing age stays unknown for all sources: scan time, including Auctioneer's row timestamp, is when it was seen, not when it was posted.
- No buyer fee is applied to the ask or the ceiling. A higher supported price reference can show an illustrative one-unit resale margin after the B-366 cut and at-risk deposit, or after cut only with an explicit unknown deposit. It is not a sale forecast.
- Set and remove emit `auction-buy-rule-set` and `auction-buy-rule-removed` on the workspace's deal-preference stream. The rules are erasable and have Recent changes undo. Private workspace backups restore only the rules into a new workspace; scans and checklist marks are not exported. Rules are explicitly listed as not taken in an existing-workspace merge, which avoids overwriting active rules or exceeding their cap.

## Verification pending

Build and generated proxy drift, workspace backup/undo and erasure, frontend checklist behavior, and player-file verification are pending integration. No addon or Connector changes.
