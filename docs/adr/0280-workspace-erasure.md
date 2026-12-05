# 0280 — Workspace erasure and residual copies

**Status:** Scope agreed; implementation blocked on verifiable replay recovery in Chronicle 19.208.0. [B-479](../product/BACKLOG.md) remains open. [ADR 0050-e](../decisions/0050-e-connector-and-workspace-retention.md) describes the shipped logical deletion flow and its limits.

## Decision

“Erase workspace permanently” is separate from logical deletion. It requires the owner's direct loopback browser session, same-origin mutation proof and an exact typed confirmation. A LAN-paired device or MCP grant cannot request erasure. The flow runs only after logical deletion commits and retains the minimal `WorkspaceDeleted` barrier for the retired ID.

Use Chronicle's event-source redaction to replace the payloads of exclusively owned sources. On the workspace source itself, select only the event types to redact so `WorkspaceDeleted` survives. For an attributable shared event containing workspace character names or account identifiers, redact the specific sequence number, not its entire source. Keep shared market data without those fields. Identify any shared records whose ownership cannot be resolved as residuals. Do not rewrite Chronicle-managed tables directly.

Remove exclusive projection rows and workspace data in Players Met and opportunity analytics, including selling evidence and model runs. Keep only the minimal non-personal metadata needed to prevent re-creation. Record an erasure-completed event without personal data only after Chronicle redaction and projection cleanup have been verified and the other server-side purges have succeeded. A request accepted by Chronicle is not a completion.

The authenticated Connector performs a separate local cleanup. Delete only files it generated for the erased workspace and only after checking the current file's scope, never its filename alone. Never delete WoW SavedVariables. If the Connector is offline or has not confirmed its cleanup, show that step as pending. Provide confirmation and completion text in Norwegian Bokmål (`nb`, the default) and English (`en`). Distinguish erased stores, pending work, retained data and manual actions in both languages.

## Storage inventory

| Store | Treatment and limits |
| --- | --- |
| Chronicle event databases and SQLite sidecars | Redact via Chronicle 19.208.0. Redaction markers and audit metadata retain source IDs and other context; in-place redaction is not a physical wipe. |
| Chronicle read models and the SQLite sink | Remove exclusive rows through supported projection removal or replay; check that other workspaces are undisturbed and that replay does not resurrect the removed rows. Keep the minimal deletion barrier. |
| `market.db` | Delete workspace-keyed opportunity observations, features, regimes, candidates, selling evidence and model runs through `AnalyticsBookHistory.DeleteWorkspace`; keep its non-personal write barrier. Retain shared price observations and aggregates subject to the field review below. |
| Players Met and saved advisor conversations | Separate per-workspace stores; their existing logical-delete reactors already request removal. Verify removal before claiming server completion. |
| Connector settings, import and cache cursors, generated addon outputs | These live on the Connector host. Clear workspace-scoped state only when ownership is verified. Generators constrain outputs to the addon directory and current Lua includes a workspace scope; the cache write cursor alone is not proof of the current file's contents. Connector input files and game data are not generated outputs. |
| Crash reports, local logs and support bundles | The crash report store and retained logs are not workspace-keyed; downloaded bundles are outside app control. Review and remove retained copies separately. |
| Backups, mirrors, downloaded workspace exports and Connector WTF backups | Old copies are unchanged. Apply the retention and restore checks in [Back up and restore](../operations/backup-restore.md#copies-and-workspace-erasure). |

`ObservedSnapshot` and `DepthLevel` carry prices, timestamps, listings and quantities, not seller names or account identifiers. The shared SQLite analytics schema uses market, item and provider dimensions rather than workspace or account columns. The full shared Chronicle events also carry text: imported `ProviderMarketKey` can originate in a SavedVariables board key, and event context is separate from the payload. Shape validation alone does not prove all historical keys or metadata are free of identifiers. Treat unresolvable historical keys or context as residuals, not as verified anonymous data.

## Prerequisites to shipping

- **Owner boundary in the packaged deployment.** The Compose publication reaches the app over a bridge; `LocalRequest.IsDirectLoopback` requires loopback socket peers. Do not relax that check or introduce trust in forwarding headers. Choose whether erasure ships first on native loopback only, or provide a dedicated trusted host entry point for the Compose deployment.
- **Historical ownership and write exclusion.** `WorkspaceContents` clears its indexes on deletion and is not a comprehensive ownership catalog. Some events carry no workspace ID and must be joined via their source history. For example, `MarkQuestCompleteManually` writes to a character source without reading a deletion barrier, and its event can re-create a `QuestJournal` row. Before redacting ownership evidence, build a durable source plan from committed history and close or guard every selected source against concurrent and later writes. Keep the original deletion event so deterministic workspace imports still refuse the retired ID after a full replay. Do not guess ownership of an unclassified source.
- **Completion evidence.** Confirm redaction and projection removal, including after an interrupted attempt, before emitting completion. Fail closed if the inventory, redaction or projection removal cannot be verified.

### Chronicle 19.208.0 preflight

Inspection of the released source and NuGet API docs confirmed that an unfiltered read by source ID returns `EventRedacted` for replaced SQLite events, and that `CompleteStream(ClosedStreamScope.ForEventSource(id))` supports a source-level append seal. Neither proves that projection repair ran. `IEventSequence.Redact` acknowledges submission without replay job IDs. The SDK exposes observer-wide state and sequence positions and can list failed partitions, but does not expose in-progress partition replays. An active observer with an advanced position and no failed partitions can still have unfinished repair work.

The kernel commits the SQL replacements before starting observer repair. If interrupted between those operations, resubmission does not recover the original event types from the already-redacted rows to schedule the missed repair. An empty job list does not distinguish completed repair from repair that never started. The partition replay RPC acknowledges submission without a job ID; replacing it with a full observer replay would touch other workspaces. Do not expose an erasure entry point until a supported, durable acknowledgement or a verified recovery operation can prove each affected observer repaired the planned sources after interruption. Do not use raw SQL against Chronicle tables to sidestep this dependency.

Verify that another workspace survives unchanged, the selected workspace has no exclusive derived rows, late writes and replay do not restore them, and an offline Connector is never reported as cleaned up. The only supported path for removal of residual history from the live local store is to export the workspaces to retain and reset the entire local store. That cannot remove other copies or guarantee physical destruction of storage media.
