# 0245 — Workspace market opportunity MCP reads

- Status: Accepted
- Related: B-465 (MR-M6c), ADRs 0232–0235, Market Reset Intelligence §15, Master Spec §16

## Context

The local opportunity screener computes and publishes rebuildable research candidates. MCP reads must not run that refresh or expose market values a source has not granted for AI disclosure. The existing `find_deals` tool is a separate workspace scan deal reader.

## Decision

- Use the existing authorized loopback read path and catalog v1.15.0. Add `discover_markets`, `get_market_overview`, `get_item_history`, `get_market_depth`, `get_source_health` and `find_opportunities`. Leave `find_deals` unchanged and `get_opportunity_plan` planned until MR-M4 provides plans.
- Discover and describe markets only from AI-permitted observations in the granted workspace. Source health reports observed age and permissible capabilities, not live status or missing observations from other scopes. Do not contact live providers.
- Limit the lookback to 30 days, lists to 20 rows per page and pages to 0–99. Report depth using the existing fixed-quantity walker, capped at 1,000 units, with the execution mode and evidence. The latest permitted observation must be complete; summary-only, partial or missing books never imply depth.
- Use the existing read-only analytics connection for cached real candidates. Check expiry and current `SourceRights.CanShowToAi` across the full lineage before pagination. No cache refresh, persistent writes or source rights changes. In demo workspaces only, use the bundled synthetic replay at its reference time when enabled and keep it out of the real cache.

## Consequences

A real workspace with only own scans has no AI-permitted evidence for these tools. Empty pages or unknown depth are normal and do not mean the workspace has no auctions. Research candidates are not personalized recommendations, predictions, completed sales or approval to act. The loopback tool additions do not enable disclosure to the built-in chat provider.
