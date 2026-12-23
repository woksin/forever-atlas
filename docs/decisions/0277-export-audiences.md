# 0277 — Private and shareable exports

Status: Implemented in source (B-476, B-492); verification pending.

## Context

The B-026 threat review (ADR 0273; [review document](../security/threat-review.md)) identifies player identifiers and free text in exports as a disclosure risk. A restore file must retain private records to recover them; that is not the same operation as sharing a summary. Source `CanExport`, `DerivedPersistence` and AI disclosure rights remain separate: an audience marker never grants redistribution, changes retention or overrides scope checks.

## Decision

Mark supported export boundaries with `ExportAudience` (HTTP metadata, browser export controls, or the equivalent local CLI/addon marker). **Private** means for the owner's local storage, tools or explicitly authorized local client. It can contain personal data and must be labelled accordingly. **Shareable** means intended to be forwarded to another person or service. Shareable outputs use purpose-specific allowlists and show what will leave the workspace; there is no generic switch to share a private export. A recipient can still infer information from structured facts and timestamps. These outputs are minimized, not guaranteed anonymous.

### HTTP boundaries

[`LoopbackBoundary`](../../ForeverAtlas/Security/LoopbackBoundary.cs) runs after routing and before MVC, minimal handlers and Arc dispatch. It reads `ExportAudience` from the selected endpoint and returns `403` for a Private endpoint unless the connection is direct loopback (not the LAN listener or a forwarded request) and proves same origin, with the bearer MCP exception below. It uses `Origin` or `Referer`; GET and HEAD can use `Sec-Fetch-Site: same-origin` only when both headers are absent. Private responses are not cached. Private MVC exports use `AspNetResult` to avoid parallel Arc command/query routes without the marker. Shareable and `NotAnExport` do not grant access or bypass origin, session, authorization, disclosure or source-rights checks.

B-492 makes the [`MapAtlasEndpoints` inventory spec](../../ForeverAtlas.Specs/Security/when_discovering_export_endpoints.cs) fail closed: each mapped route needs a Private or Shareable audience, or an exact HTTP method and route template on the reviewed non-export allow-list in that spec. `NotAnExport` metadata alone does not exempt a mapped route. The separate Arc query check and runtime routing policy are unchanged.

| Route | Audience | Included data or exemption |
| --- | --- | --- |
| GET `/api/workspaces/{workspaceId:guid}/export`, `/api/workspaces/{workspaceId:guid}/export/limits` | Private | Owner's recovery file and limits; preserves portable exclusions and `BuffEvidence.CanReadPersonalLog` stripping. |
| GET `/api/workspaces/{workspaceId:guid}/reports/{ledger.csv,farm-sessions.csv}` | Private | Accounting evidence and stable IDs. |
| POST `/api/addon/goals/export` | Private | Goal data for the local addon. |
| POST `/api/addon/targets/export` | Private | Target data for the local addon. |
| POST `/api/addon/level-splits/export` | Private | Best completed times across the workspace roster. Split rows contain only level and seconds; the separate Connector scope identifies the target login and build. |
| POST `/api/addon/tooltip-prices/export` | Private | Selected character market prices for tracked items; account, build and character scoped. |
| POST `/api/today/export/recommendations` | Private | Recommendations for the local addon. |
| POST `/api/agenda/export/upcoming` | Private | Agenda and character scope for the local addon. |
| POST `/api/workshop/export/shopping` | Private | Shopping data for the local addon. |
| POST `/api/progression/raid-prep/export` | Private | Raid prep for the local addon. |
| POST `/api/market/sell/export` | Private | Sell data for the local addon. |
| POST `/api/market/sell/hints/export` | Private | Sell hints for the local addon. |
| POST `/api/market/opportunities/checklist/export` | Private | Opportunity checklist for the local addon. |
| POST `/api/inventory/also-on/export` | Private | Alt holdings for the local addon. |
| POST `/api/inventory/mail-routing/export` | Private | Mail routes for the local addon. |
| POST `/api/today/export/html-snapshot` | Shareable | One-document aliases by default; own active names and finances are separate opt-ins. |
| Arc `SimulatorEquipmentForCharacter` query (`/api/progression/gear/simulator-export/simulator-equipment-for-character`) | Shareable | Item, slot and enchant IDs with observation metadata. Classified on the query; the copy drops the metadata. |
| Arc `SpecSnapshotForCharacter`, `TransferChecklistForItem`, `TransferNeedsForRecipient` queries | Not an export | In-app talent and transfer-planning reads. |
| POST `/api/diagnostics/bundle` | Shareable | Allowlisted machine facts, redacted config indicators, catalog names, aggregate observer errors, database sizes, message-free warning/error summaries and explicitly selected redacted crash payloads. No raw logs, paths or crash record IDs. |
| GET `/api/diagnostics/crashes` | Private | Local crash preview and record IDs. |
| POST/DELETE `/api/diagnostics/crashes`; DELETE `/api/diagnostics/crashes/{id:guid}`; GET/PUT `/api/diagnostics/crashes/preference` | Not an export | Local capture, deletion and preference only. |
| GET `/api/diagnostics/health` | Not an export | Redacted in-app health view; not the support ZIP. |
| POST `/api/advisor/{workspaceId:guid}/{preview,ask}` | Shareable | Exact provider document preview and the one-use consent and budget flow. Evidence is alias-only by default; names and eligible text require explicit opt-in. |
| GET `/api/advisor/{workspaceId:guid}`; POST `/api/advisor/{workspaceId:guid}/{provider,disable,privacy,consent,revoke}` | Not an export | Configuration, budget status and consent management; none sends evidence. |
| GET `/api/advisor/{workspaceId:guid}/conversations`, `/api/advisor/{workspaceId:guid}/conversations/{id:guid}` | Private | Stored conversation summaries and transcripts. |
| POST `/api/advisor/{workspaceId:guid}/conversations/{id:guid}/{rename,delete}` | Not an export | Local conversation changes only. |
| GET `/api/advisor/{workspaceId:guid}/proposals` | Private | Proposal inbox and details. |
| POST `/api/advisor/{workspaceId:guid}/proposals/settings`, `/api/advisor/{workspaceId:guid}/proposals/{proposalId:guid}/{approve,reject}` | Not an export | Local proposal settings and decisions. |
| GET `/api/advisor/{workspaceId:guid}/mcp-disclosure` | Private | Local disclosure history. |
| `/mcp` (enabled) | Private | Direct loopback and a workspace-bound, expiring bearer grant are required. `LocalBoundary(Mcp: true)` skips the same-origin proof; requests with `Origin` are refused. See the [connection instructions](../integrations/mcp.md). |
| `/mcp` (disabled) | Not an export | Returns 404 without releasing data. |

### Browser, addon and local commands

These are not separate HTTP routes. Private copies remain in the owner's browser or tools; server enforcement applies to the HTTP routes providing their input.

| Path | Audience | Included data and review point |
| --- | --- | --- |
| `scripts/local.mjs backup` using `scripts/local-backup.mjs` | Private | Offline database archives for recovery. The restore helper validates and stages the archive locally. |
| Connector WTF backup/restore (`WtfBackupCommand`) | Private | Account-scoped WTF files and restore safety copies in the local vault. |
| Connector `backup-card` and Storage print/copy | Private | Local backup metadata. |
| Account snapshots (`AccountExport` inside workspace JSON; addon's `/fatlas export` and SavedVariables) | Private | Local import/restore data, including character identities. No separate account download route at the reviewed base. |
| Accounting CSVs (including B-467 ledger), farming and trade-performance CSVs, sell results and relist TSV | Private | Owner's transaction, valuation and analysis evidence; not anonymous, even when source rights permit export. |
| Full workspace Today advice Markdown/JSON, recap Markdown, conversation Markdown, and local print/copy actions | Private | Owner reports; can include identifiers or entered text. Group-run print is private, unlike its separate chat copy. |
| Week and raid ICS | Private | Owner calendar imports; can contain schedules, titles, character labels and stable calendar keys. |
| Companion-to-addon JSON and Connector-generated Lua | Private | Recommendations, agenda, login/route, shopping, raid prep, targets, goals, sell hints, opportunities, mail, alt holdings and level splits; scoped to the owner's client. Not a public export format. |
| Addon edit-box copies, Auctionator and raid-prep shopping strings, Pawn tags, TomTom waypoints and notes' `/way` lines | Private | Local inputs to local WoW forms or tools. Addon-generated data is distinct from group or trade chat text. |
| Today's offline HTML snapshot | Shareable | One-document aliases by default. The owner may opt in to their own active character names; no GUIDs, foreign names, workspace labels, note or mail/guild text. Optional financial totals remain off by default. The reviewed HTML and saved file use the same bytes. |
| Share cards (PNG) | Shareable | Character: active alias, class, level, profession skills, played time and up to three earned feat medals (labelled character or workspace). Week: dates, activity and plan/match counts, active aliases. Personal best: record type and date; fastest level also has an active alias, level and played time. Feat: feat, medal, earned date and active alias. Wrapped: slide type, that slide's record counts and active alias; no gold opt-in. Demo cards are labelled. Separate opt-ins replace aliases with the owner's own active names or include recorded balance, net weekly gold, a gold-based record value or a gold feat's medal threshold. No IDs, workspace labels or free text. The PNG preview, file and clipboard use the same bytes; rendering is local with no upload. |
| Level splits JSON | Shareable | Format version, known ruleset, opt-in class token, typed nickname (defaults to `Runner`), and completed levels with played seconds and estimate flags. No automatic character name, ID, realm or date; the saved text is the exact preview. Imported files are validated and stay in this browser. |
| Group-run summary, trade chat lines, simulator gear string | Shareable | Group readiness uses counts, item IDs and timings rather than character, run or checklist prose. Trade chat keeps direction, quantity, item ID and unit price. Simulator output uses slot/item/enchant IDs. The exact string is visible before copy. |
| Provider-bound Advisor prompt | Shareable | The preview includes the explicitly typed question. Default evidence uses document-local aliases, not character or batch IDs, names or user-authored labels. Remove private details from the question. |
| Connector `export-diagnostics` | Shareable | Aggregate payload visible in the terminal before forwarding. |
| Community publication | Not implemented | No live community publish route is available to classify. A future publish flow must be shareable, typed and previewed; it also needs independent source rights. |

## Verification

Specs cover route classification, origin and transport refusal, default aliases, opt-in names, and exclusion of foreign identifiers, route free text and provider evidence labels. Build, spec execution, native MCP client compatibility, and English and Bokmål preview/copy flows remain to be verified.
