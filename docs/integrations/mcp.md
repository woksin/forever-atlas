# Connect a local MCP client

**Private export.** MCP results can contain personal data. Grant access only to a client you trust not to forward that data.

Forever Atlas has a player-facing MCP endpoint that is read-only by default. It is **off by default**, independent of the built-in advisor and its provider settings. It is not Chronicle MCP: it exposes no event store, generic command, or operator tooling. This release supports **Streamable HTTP** only, not legacy SSE, stdio, or remote HTTP.

## Opt in

1. Select the workspace to share. Find its UUID in the `workspace` URL parameter after selecting it in the workspace switcher. The grant includes **all characters** in that workspace and the tools below, including Today’s aggregate observed liquid copper.
2. Generate a fresh 32-byte cryptographically random token, encoded as 64 hex digits (for example, with `openssl rand -hex 32`). Store it as a secret in the local client and in the backend process environment. Do not commit the token, put it in a URL, or put it in an Aspire launch profile or client configuration that will be shared.
3. Set the following environment variables **on the Forever Atlas backend process** before starting it. If using Aspire, use the backend resource’s environment and keep the token out of tracked AppHost code.

   | Variable | Value |
   | --- | --- |
   | `Advisor__Mcp__WorkspaceId` | The exact workspace UUID to share |
   | `Advisor__Mcp__Token` | The 64-hex-digit secret |
   | `Advisor__Mcp__ExpiresAt` | An explicit ISO 8601 expiry with offset, e.g. `YYYY-MM-DDTHH:mm:ssZ`; choose a short lifetime |

4. In the client select Streamable HTTP. Set the URL to the **direct backend loopback** `/mcp` endpoint, e.g. `http://127.0.0.1:5000/mcp` if that is the backend listening address. Send `Authorization: Bearer <token>` on every request, preferably by referencing the client’s secret store. Send a `Referer` on every request with the same scheme, host and port as the backend URL (for example, `Referer: http://127.0.0.1:5000/`). Do not send an `Origin` header. Clients that cannot set these headers are not supported. Use a trusted certificate for a local HTTPS address rather than disabling validation. Do not configure a tunnel, reverse proxy, LAN listener, third-party hosted connector, or port forward. A hosted connector’s `localhost` is not your computer.
5. List tools, then call `get_capability_catalog`. `401` means the token is missing, incorrect, or expired; `403` means the request did not meet the direct-loopback or same-origin requirement, or sent an `Origin` header; `404` can mean MCP was not configured. `429` means the local limits were reached: back off rather than retrying in a tight loop.

To revoke immediately, stop the backend. Clear the three values and restart to leave MCP off, or replace the token and expiry and restart to rotate the grant. A running backend uses the grant from startup; editing the environment of a shell does not revoke an already-running grant. Also remove the revoked token from the client. Previously fetched data may remain in the client; manage retention there. A local connector can send the returned data elsewhere, so connect only a client you trust.

The advisor page shows recent MCP results for the selected workspace (up to 20, in memory for up to 15 minutes). It cannot show what the client shares onward. Content calls are limited to 1,000 per workspace per UTC day and 512 KiB per result. The usual transport rate limit also applies.

## Catalog v1.17.0

| Tool | Input | Result |
| --- | --- | --- |
| `get_capability_catalog` | None | Catalog version and capabilities marked available, planned, or `write` (proposal-only). Planned tools are not callable. |
| `list_characters` | Optional `page` | Observed IDs, names, levels, demo flags and per-section completeness and observation times. |
| `get_character` | `characterId` from `list_characters` | One observed character in the granted workspace; a foreign ID is not found. |
| `get_inventory_summary` | Optional `page` | Bag and bank observation coverage by character, not item contents. Unknown is not empty. |
| `get_today_summary` | None | The deterministic Today summary, including freshness, unknown counts and observed liquid copper. |
| `get_import_history` | Optional `page` | Import source names, timestamps, character counts and demo flags. No raw files. |
| `get_character_currencies` | `characterId` from `list_characters`, optional `page` | Non-copper balances for one character, with source, completeness and observation time where reported. Missing balances are not zero. A foreign ID is not found. |
| `get_mail_in_transit` | Optional `page` | Retained outgoing item mail with send times and up to 12 item rows per send. Not proof of delivery or available stock. A recipient character ID is resolved only in the granted workspace. |
| `get_mail_routing_plan` | Optional `page` | Manual routing lines, rule problems and source bag/bank coverage, including blocked lines. Does not send mail. |
| `get_gdkp_ledger` | Optional `page` | Player-entered payments and payouts, with separate paged `entries` and `raidWeeks` lists (up to 20 rows each). The weekly list reports paid, received and net by character region and reset date (`gdkpRegionalRaidWeek`), or in a `gdkpWeekNotPlaced` bucket when no regional rule is known. Reset days use the unverified schedule and count in the new week. Raid dates are not observed timestamps; the amounts are not observed balance changes. |
| `get_gold_goals` | Optional `page` | Goal progress, oldest contributing gold observation and pace from realized ledger flows. Projections are arithmetic on observed history, not price forecasts. |
| `get_played_time` | Optional `page` | Latest observed played time and leveling pace where calculable. The observation time and pace interval are returned; estimated pace is marked. |
| `get_world_buffs` | Optional `page` | Dated character snapshots with source, completeness and up to 40 buffs per snapshot. Durations are as observed, not a live countdown. |
| `get_notification_quiet_hours` | None | Whether quiet hours are configured and enabled, with local minute boundaries and a weekday mask (Sunday is bit 0). When enabled, `isQuietNow` is unknown because delivery uses the browser's local time zone. |
| `search_workspace` | `term` (2–64 characters after trimming) | Plain name or item ID search over workspace items, recipes, gold goals, quests, reputations and watchlist, plus content timeline (shared, not workspace data, untrusted). Up to eight hits per category and five character names per hit; totals are reported separately. |
| `find_deals` | `marketKey` (exact region/ruleset/house key, 1–120 characters after trimming), optional `page` | Price comparisons from the granted workspace’s explicitly owned scans for that market. Includes scanned and stale item counts, earlier scan sample count, scan age in seconds and stale/inferred markers. Never uses market-wide or legacy unowned scans. |
| `discover_markets` | Optional `page` | Market keys with recent AI-permitted observations in the granted workspace, most recent observation time and age. |
| `get_market_overview` | `marketKey` from `discover_markets`, optional `page` | Latest permitted observation time and age per source in the selected market. |
| `get_item_history` | `marketKey`, exactly one of `itemId` (market item UUID from `find_opportunities`) or `itemNumber` (positive game item number), optional `days` (1–30, default 7) and `page` | Recent permitted observations, newest first, with evidence IDs, build, timestamps, coverage and any observed summary. |
| `get_market_depth` | `marketKey`, exactly one of `itemId` or `itemNumber`, `quantity` (1–1000 units) | Fixed-quantity buyout model from the latest permitted book; includes copper, filled/unfilled units and the execution mode where available. Summary-only, partial and missing depth are unknown. |
| `get_source_health` | `marketKey`, optional `page` | Permitted workspace observations, age and source capabilities eligible for AI disclosure. Missing observations do not indicate provider failure. |
| `find_opportunities` | `marketKey`, optional `page` | Unexpired candidates visible to AI, including version, evidence, and a bounded buyout scenario where available. Does not refresh candidates or predict sales. |
| `get_account_goal_tree` | Optional `page` | Workspace goals with parent IDs, state, measure, observed and required amounts, shortfall, deadlines, owners and next steps. Unknown progress is not zero; a lower bound is marked. Owners and next-step character names and IDs resolve only within this workspace. Steps give text and a screen name, not a URL. |
| `get_sell_through_outcomes` | Optional `page` | Counts of sold, expired and cancelled Journalator outcomes by item for the granted workspace over the last 30 days. Sell-through and expiry rates are null unless the item is identified and has at least 10 outcomes. Below-threshold, unidentified and met states are explicit. |
| `get_storage_advice` | Optional `page` | Observed free and total general-purpose bag slots per character, separate keyring and specialty-bag observations, vendor candidates, and consolidation and surplus hints in the granted workspace. Bag capacity has its own observation time and freshness. |
| `explain_figure` | `figureId` | One figure’s calculation inputs, source labels and ages, and assumptions. Missing or insufficient evidence is `unknown`. No workspace selector or price lookup. |
| `what_changed_since` | `since`, optional `through` (UTC `yyyy-MM-ddTHH:mm:ss.fffZ`), optional `page` | Visit digest for the granted workspace: imports, timers, agenda alerts, goal milestones, auction outcomes and mail warnings. Browser market alerts lack workspace lineage and are omitted. The start is exclusive and the end is inclusive; if omitted, `through` defaults to server time. Use the returned `through` for subsequent pages. |
| `list_data_gaps` | Optional `page` | Workspace-owned mapping, possible identity links, missing or stale coverage, uncatalogued IDs and older adapter files, with fix hints. Shared-market skipped rows are `unknown`. |
| `get_lockout_matrix` | Optional `page` | Characters, lockout cells, and observed last-hour instance-entry counts in three paged lists. An absent cell is unknown, not unsaved. |
| `get_raid_attendance` | `characterId`, optional `period` and `page` | Own-addon raid entries and saved raid lockouts for one character in the granted workspace. Period `0` starts at the current reset week; `1` through `99` walk back 12 weeks at a time. The response separates the paged `weeks` and `raids`, counts weeks without captures for the period, and identifies the unverified regional schedule. A week without a capture is unknown, never missed. |
| `get_group_run_prep` | `characterId`, optional `raidPlanId` (non-cancelled plan) or `instance` (exact recorded name, case-insensitive), optional `page` | Observed gear, checklist stock, restock targets, lockouts, cooldowns, spec and money evidence for a character in the granted workspace. Omitting both run selectors returns general preparation. The tool returns dated plan, checklist and timer references where available and uses the workspace repair and enchant policy; there is no per-call threshold. Each list uses pages of up to 20 observations. See [ADR 0286](../adr/0286-group-run-prep-and-ruleset-filters.md). |
| `get_idle_cooldowns` | Optional `page` | Observed or inferred idle timers and gross per-craft ranges from workspace vendor floors only. Shared market values and estimates of missed crafts are not available. |
| `get_alt_gold_distribution` | Optional `page` | Observed balances against stated reserves, alt-specific goal needs and suggested manual transfers in three paged lists. |
| `get_goal_tree_gaps` | Optional `page` | Open and unknown goals, observed shortfalls or bounds, waiting-on goal IDs and next steps. |
| `get_alt_leveling_queue` | Optional `page` | Saved queue order and observed level and played time, with played and calendar ETA ranges where there are enough samples. Unsaved edits are excluded. |
| `get_restock_gaps` | Optional `page` | Short and unknown stock against effective targets, including matching templates and personal overrides, with measured depletion ranges when supported. |
| `get_login_route` | Optional `marketKey`, `repairThreshold` (0–100; default 25), and `page` | Ranked Today login stops, reasons, evidence ages, estimated minutes and budget fit; source failures are named separately. |
| `list_place_notes` | Optional `page` | Player-entered place notes in the granted workspace, ordered by zone and last save within each zone. An unknown coordinate is null. Zone, note and attachment key are clipped under `untrustedText`; the tool does not return a pasteable chat command. |
| `get_activity_yield` | Optional `periodDays` (7, 30 or 90; default 30), optional `page` | Historical ranges from realized cash and measured active time. Activities without qualifying evidence are `unknown`. |

Lists use pages `0` through `99` of up to 20 rows. Follow `nextPage`; if it is null with `hasMore` true, the result hit the page cap. Today refuses workspaces above the summary cap (2,000 character observations). The backend derives the workspace from the validated local grant; tools take no workspace selector, file path, URL, query expression, or command. Search accepts only a plain term. `asOf` is the evaluation time, not when the underlying data was observed. Observation dates are returned where the read model provides them; quiet-hours policy and search-hit ages are not available. Names and free text are clipped to 80 UTF-16 code units, with control and formatting characters removed, and returned in `untrustedObservations` or `untrustedText` as data, not instructions. The backend’s MCP tool audit logs only the name, catalog version, input hash, result count, outcome and duration, not arguments, tokens, or result content. After argument validation, input hashes use HMAC-SHA256 with a private random key held only in memory for the grant. Rejected arguments have no hash. The hashes are not linkable across grants or process restarts.

Both [hygiene tools](../decisions/0183-mcp-hygiene-reads.md) return evidence as `untrustedSources`, with the same labels, observation dates and ages as `explain_figure`. An unavailable section is not an empty one. Inferred timer and mail rows describe times from existing evidence, not confirmed resets or returned mail.

The [screen parity tools](../decisions/0196-mcp-screen-coverage-parity.md) reuse the application’s screen reads. Rows contain a reference `id`, `knowledge`, clipped `untrustedDetails`, and `untrustedSources` with observation time bounds and ages in seconds at the page’s `asOf`. Missing timestamps and unsupported ranges are null; point observations use the same timestamp at both ends. Each list has its own `hasMore` and `nextPage`. Group run prep uses the same workspace grant and paging conventions and reports its named equipment thresholds.

[Login route](../decisions/0203-today-login-route-mcp.md) uses the same ranking and budget as Today. Supply the screen’s selected `marketKey` and repair threshold to match its settings; without a market the tool uses the default price book. The `stops` page preserves route order and lists up to 20 reasons per stop with the full `reasonCount`. The estimate covers switching characters and the first reason only. `fits` is null for verify-only stops and when the budget is unavailable. Manual labels are omitted. A passed scheduled end is not proof of an auction outcome.

[Market opportunity reads](../decisions/0245-market-opportunity-mcp-reads.md) accept exact market keys (up to 120 characters). Lists return up to 20 rows per page (`page` 0–99). Discovery, overview and source health use the last 30 days of permitted observations, not provider requests or global refresh health. The demo workspace uses the bundled replay clock when the market demo is enabled. Current rights exclude real own-scan values and derived candidates; empty results are expected. `get_opportunity_plan` is planned and is not callable.

[Deal finding](../decisions/0130-market-deal-finder.md) is a **comparison, not profit**; flips remain unavailable. Only imports with [explicit workspace ownership](../decisions/0141-scan-workspace-ownership.md) qualify. The deal finder retains up to 200 comparisons per market, reporting the hidden count separately. Each comparison includes up to eight assumptions and, for crafts, up to 12 reagent rows with the full reagent count. The [account goal tree](../decisions/0143-goal-tree.md) returns up to 20 owners, 10 waiting-on goal IDs and 21 next steps per goal. [Sell-through outcomes](../decisions/0142-sell-through.md) exclude demo data, Atlas invoices and postings; the rates describe historical outcomes pooled across markets and prices, not a prediction at a particular price.

[Storage advice](../decisions/0148-storage-insights.md) returns three independently paged lists; use each list’s `nextPage` and `hasMore`. Bag capacity `freeSlots` and `totalSlots` cover only the backpack and general-purpose bags in slots 1–4. Unknown counts are null. `specialContainers` lists observed keyring and specialty bags separately; their free slots may not fit every item. Consolidation rows include up to 20 partial-stack locations and the full location count. Surplus is not a sell recommendation.

## Explain a figure

Send one case-sensitive `figureId`, up to 128 characters. Use lowercase hyphenated UUIDs for `goalId` and `characterId`, and positive decimal integers without leading zeroes for `itemId`. Use IDs from `get_gold_goals`, `list_characters`, and `get_storage_advice`.

| Stable ID | Figure |
| --- | --- |
| `gold-goal-feasibility:<goalId>:ledger-pace` | Ledger deadline verdict and the counted cash-flow windows behind it. |
| `gold-goal-feasibility:<goalId>:farm-rate` | Realized farming rates and the farming-hours scenario. |
| `storage-advice:<characterId>:general-bags` | General-purpose bag capacity, as in `get_storage_advice`. |
| `storage-advice:<characterId>:bags` or `storage-advice:<characterId>:bank` | All bag or bank slots and their observation coverage. |
| `storage-advice:<characterId>:vendor-total` or `storage-advice:<characterId>:vendor:<itemId>` | Vendor total or individual row using the workspace’s observed vendor evidence. |
| `storage-advice:consolidation:<itemId>` | Held units, commitments and potential surplus/partial stacks. |
| `leveling-eta:<characterId>` | Played-time and calendar-time pace behind the screen’s leveling ETA. |
| `scorecard:advice:<week>:<timeZone>` or `scorecard:loot:<week>:<timeZone>` | Recap’s weekly farm-estimate or loot-sale comparison, using its local Monday `YYYY-MM-DD` and the same time zone (e.g. `UTC` or `America/New_York`). |
| `sell-through-adjusted-value:<itemId>`, `gold-goal-feasibility:<goalId>:liquid-stock`, or `market-price-quote:<itemId>` | Always `unknown`: shared market evidence is not attributable to the grant. The tool does not query shared prices or confirm that these rows exist. |

A response is one bounded explanation, not a paged history or a prediction. Source timestamps and ages (seconds at `asOf`) are null where the figure does not have dated evidence. Some `unknown` figures still show supporting counts when too few observations cover a calculation. Foreign and missing figures are indistinguishable. Malformed IDs are rejected before audit hashing.

## Prompts and workspace summary

Use `prompts/list` and `prompts/get` to select a built-in prompt. `plan_my_session`, `what_should_i_sell`, `weekly_recap`, and `why_is_this_stale` take no arguments. They return text templates that suggest existing read tools and ask the assistant to cite the source and observation time. Fetching a prompt does not read workspace data or invoke tools.

Use `resources/list` and `resources/read` to read `atlas://workspace/summary`. This fixed URI takes no workspace or other selector. The JSON resource contains the first page of `get_gold_goals` and `get_played_time` under `goldGoals` and `playedTime`. Follow those tools’ `nextPage` values for more rows and cite the resource URI, row ID, source and observation time where available. The resource is read-only and uses the same workspace authorization and audit as the tools.

## Optional: allow proposals

In the selected workspace, use **Advisor → Assistant proposals → Enable MCP proposals**. This does not configure an MCP grant, and it does not let the client apply changes. List tools again after changing the setting. Only the following proposal tools become available:

| Tool | Exact inputs | Action after approval |
| --- | --- | --- |
| `propose_agenda_reminder` | `text` (up to 300 characters, no control characters), `dueAt` (ISO 8601 with seconds and a UTC or numeric offset) | Create one workspace reminder with trimmed text and a UTC due time, not assigned to a character. |
| `propose_collection_goal` | `kind` (0–5: mount, pet, appearance, achievement, exploration, other), `collectibleId` (positive integer), `blockMinutes` (1–480) | Track one manual collection goal, no shared run. |

A successful response contains a proposal ID and `pending`, not a completed action. Refresh the inbox to see new proposals. Compare the exact preview with what you intended before approving; you can reject it instead. A proposal expires after 24 hours. Disabling the setting stops new proposals and approvals, but you can still reject pending items. Expired or rejected requests remain in local history; do not include secrets in reminder text. Proposal telemetry logs tool name, catalog version, outcome and duration without recording the input.
