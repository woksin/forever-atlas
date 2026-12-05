# 0277 — Private and shareable exports

Status: Implemented in source (B-476); verification pending.

## Context

The B-026 threat review (ADR 0273; [review document](../security/threat-review.md)) identifies player identifiers and free text in exports as a disclosure risk. A restore file must retain private records to recover them; that is not the same operation as sharing a summary. Source `CanExport`, `DerivedPersistence` and AI disclosure rights remain separate: an audience marker never grants redistribution, changes retention or overrides scope checks.

## Decision

Mark supported export boundaries with `ExportAudience` (HTTP metadata, browser export controls, or the equivalent local CLI/addon marker). **Private** means for the owner's local storage, tools or explicitly authorized local client. It can contain personal data and must be labelled accordingly. **Shareable** means intended to be forwarded to another person or service. Shareable outputs use purpose-specific allowlists and show what will leave the workspace; there is no generic switch to share a private export. A recipient can still infer information from structured facts and timestamps. These outputs are minimized, not guaranteed anonymous.

| Path | Audience | Included data and review point |
| --- | --- | --- |
| Workspace JSON, offline `local.mjs backup`, Connector `backup-card` and its Storage print/copy | Private | Owner's recovery data or backup metadata. Existing portable exclusions, including players-met data, still apply. |
| Account snapshots (`AccountExport` inside workspace JSON; addon's `/fatlas export` and SavedVariables) | Private | Local import/restore data, including character identities. No separate account download route at the reviewed base. |
| Accounting CSVs (including B-467 ledger), farming and trade-performance CSVs, sell results and relist TSV | Private | Owner's transaction, valuation and analysis evidence; not anonymous, even when source rights permit export. |
| Full workspace Today advice Markdown/JSON, recap Markdown, conversation Markdown, and local print/copy actions | Private | Owner reports; can include identifiers or entered text. Group-run print is private, unlike its separate chat copy. |
| Week and raid ICS | Private | Owner calendar imports; can contain schedules, titles, character labels and stable calendar keys. |
| Companion-to-addon JSON and Connector-generated Lua | Private | Recommendations, agenda, login/route, shopping, raid prep, targets, goals, sell hints, opportunities, mail and alt holdings; scoped to the owner's client. Not a public export format. |
| Addon edit-box copies, Auctionator and raid-prep shopping strings, Pawn tags, TomTom waypoints and notes' `/way` lines | Private | Local inputs to local WoW forms or tools. Addon-generated data is distinct from group or trade chat text. |
| Loopback MCP reads | Private | Grant-scoped local access, not anonymous. The owner should trust the client and its forwarding settings. The API does not allow anonymous public redistribution or promise control of the client after local delivery. |
| Today's offline HTML snapshot | Shareable | One-document aliases by default. The owner may opt in to their own active character names; no GUIDs, foreign names, workspace labels, note or mail/guild text. Optional financial totals remain off by default. The reviewed HTML and saved file use the same bytes. |
| Group-run summary, trade chat lines, simulator gear string | Shareable | Group readiness uses counts, item IDs and timings rather than character, run or checklist prose. Trade chat keeps direction, quantity, item ID and unit price. Simulator output uses slot/item/enchant IDs. The exact string is visible before copy. |
| Provider-bound Advisor prompt | Shareable | Provider preview and one-use consent cover the selected evidence and the explicitly typed question. Evidence contains counts, timestamps and section status with per-list aliases, not character or batch IDs, character names, or source labels. Users should not type others' identifiers or private text in the question. |
| Support ZIP, selected crash artifacts and Connector `export-diagnostics` | Shareable | Existing contents preview and optional crash selection; Connector shows the aggregate payload directly. Diagnostics redaction is independently tracked by B-480. No changes to the sanitizer or its masking rules here. |
| Community publication | Not implemented | No live community publish route is available to classify. A future publish flow must be shareable, typed and previewed; it also needs independent source rights. |

## Verification

Specs cover default aliases, opt-in own names, and exclusion of foreign identifiers, route free text and provider evidence labels. Run them with the integration build and verify the English and Bokmål preview/copy flows in a synthetic workspace. The CodeScene review does not substitute for these checks.
