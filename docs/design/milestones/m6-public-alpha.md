# M6 - Public alpha delivery

Design for MASTER_SPEC §14 (addon publication and application distribution), §19 (CI/CD, observability, operational readiness) and §17 (security, privacy, policy). Status: design only.

Goal: a stranger can install the companion (local or self-hosted), install the addon, import data, back it up, restore it, and delete it, with release artifacts that were tested on clean machines. Nothing is advertised that was not verified. If infrastructure or approvals are missing, ship the artifact plus exact manual steps and mark the release blocked (A26).

## Scope

- Local package (Mode A) and self-hosted Compose (Mode B), SQLite persistence, loopback hardening.
- Backup, restore, export, workspace deletion with the documented erasure procedure.
- Device pairing and revocation for Mode B.
- Diagnostics screen and redacted support bundle; observability per §19.
- Addon zip, reproducible, hashed; CurseForge submission prepared, uploaded only when authorized.
- Release site and documentation (user docs listed in §21).
- Source policy matrix shipped in repo and visible in Settings.
- Real-client test report for the addon, security review.

Out of scope: hosted multi-tenant service (Mode C), native desktop installer if a supported Chronicle kernel binary is unverified (ship tested Compose prerequisite instead, §14.2), macOS and ARM until verified, auto-update.

## User journeys

| Journey | Outcome |
| --- | --- |
| Install local app on Windows | Download from GitHub Releases, verify checksum, run launcher or Compose per the tested path, open the dashboard on loopback, see demo and onboarding. No SDK or npm required for the end user only if a bundled runtime was verified; otherwise documented Docker prerequisite. |
| Install addon | Download from CurseForge (after approval) or GitHub Release zip, extract the `ForeverAtlas/` folder, restart the client for a new addon, `/reload` for updates. |
| Back up and restore | Settings > Data > Create backup produces a consistent archive (Chronicle store plus app SQLite databases, WAL-safe). Restore into a clean install and verify counts. |
| Delete my data | Settings > Data > Delete workspace. Explicit confirmation naming what is removed (workspace data, caches, AI logs, connector mappings) and what is not (WoW state, backups already made). |
| Connect a second PC to a self-hosted server | Server shows a one-time pairing code. Connector enters it, device appears in Devices, can be revoked, token rotates. |
| Report a problem | Diagnostics page shows health checks; "Download support bundle" previews redacted contents before saving. |
| Check a source's rights | Settings > Sources shows each adapter's policy row, last review date, retention rule and attribution. |

## Event model

Where an event would be erased with a workspace, it must not be the only record of the deletion. Deletion and device facts therefore live in the app-global domain store (non-sensitive), not in the workspace namespace (§6.2, §17).

### Events

| Event | Event source | Store | Payload |
| --- | --- | --- | --- |
| `DevicePairingStarted` | `PairingId` | workspace | `WorkspaceId`, expires-at, code hash (never the code) |
| `DevicePaired` | `DeviceId` | workspace | `WorkspaceId`, device label (user-entered), connector version, scopes, `PairedAt` |
| `DeviceTokenRotated` | `DeviceId` | workspace | `RotatedAt` (no token material) |
| `DeviceRevoked` | `DeviceId` | workspace | `RevokedAt`, reason enum |
| `BackupCreated` | `BackupId` | app-global | `WorkspaceId`, schema/app versions, size, content hash, `CreatedAt`, location class (local path alias, not raw path) |
| `BackupRestored` | `BackupId` | app-global | `RestoredAt`, verification result enum |
| `WorkspaceDataExported` | `ExportId` | app-global | `WorkspaceId`, scope list, `ExportedAt` |
| `WorkspaceDeletionRequested` | `DeletionId` | app-global | `WorkspaceId`, requested-at |
| `WorkspaceDeleted` | `DeletionId` | app-global | `CompletedAt`, steps completed list, residual-risk enum (`BackupsRetained`, `None`) |
| `ReleaseChannelSelected` | `WorkspaceId` | workspace | channel enum |
| `SourcePolicyReviewed` | `SourceId` | app-global | review date, policy version, allowed retention class |
| `DiagnosticsBundleCreated` | `BundleId` | app-global | size, redaction ruleset version |

Operational job state (backup progress, release checks) stays outside the event store (job tables), per §8.

### Commands

`CreateBackup`, `RestoreBackup` (validates schema compatibility and hash; refuses if the running app version is older than the backup), `ExportWorkspaceData`, `RequestWorkspaceDeletion` (requires a typed confirmation phrase), `ConfirmWorkspaceDeletion`, `StartDevicePairing`, `CompleteDevicePairing` (connector, one-time code), `RotateDeviceToken`, `RevokeDevice`, `SelectReleaseChannel`, `CreateDiagnosticsBundle`, `AcknowledgeSourcePolicy` (user view of the matrix; the policy matrix itself is repo data).

### Read models

| Read model | Source |
| --- | --- |
| `Devices` | reducer over device events; live per workspace |
| `Backups` | projection of `BackupCreated`/`BackupRestored`; live |
| `DeletionStatus` | projection of deletion events (global store) |
| `SourcePolicies` | from repo matrix plus `SourcePolicyReviewed`; shown in Settings > Sources |
| `SystemHealth` | query composed from checks (storage, Chronicle connection, observer lag, provider health, disk, addon schema state); not events |
| `ReleaseStatus` | static data from the release manifest (version, hashes, known issues) |

### Deletion procedure (design)

1. Stop connectors for the workspace (device mappings revoked).
2. Delete the Chronicle namespace/store for the workspace using the supported mechanism. If Chronicle offers no narrower supported operation, full-workspace delete and recreate is the only guaranteed path; the UI says so (§17).
3. Delete analytical rows scoped to the workspace, caches, evidence records, AI conversation storage (from M9), pairing secrets and connector mappings.
4. Record `WorkspaceDeleted` in the global store with the residual-risk note about retained backups and their expiry.
5. Verify by query that no workspace-scoped rows remain (a spec asserts this on real SQLite storage).

## Screens and routes

| Route | Surface |
| --- | --- |
| `/settings/data` | Backup, restore, export, deletion wizard |
| `/settings/devices` | Pairing code, device list, rotate, revoke |
| `/settings/sources` | Source policy matrix, health, capabilities |
| `/settings/diagnostics` | Health checks, logs link, support bundle preview |
| `/settings/about` | Versions, channel, hashes, licenses, SBOM link, known issues |
| Release site (static, separate) | Download matrix, hashes, setup guide, privacy, source, support, FAQ, source-policy links, demo-labeled screenshots, CurseForge link only after verification |

## Distribution design

- Artifacts: companion/server per OS (Windows x64 first, Linux x64 as tested), Docker image on GHCR (pinned dependencies, non-root, health check, loopback defaults), example Compose with no secrets, addon zip, `SHA256SUMS`, SBOM, release notes, test report. Addon version and app version are independent with a schema compatibility matrix.
- Compose uses a pinned, tested Chronicle tag (not `latest-development-slim`). Chronicle admin, Workbench and metrics are not exposed beyond the host. One writer per SQLite database; no network file systems, no replicas.
- Loopback hardening: bind loopback, per-install session credential, Host and Origin validation, CSRF protection, strict CORS. This guards against malicious web pages and DNS rebinding.
- Addon zip: top-level `ForeverAtlas/` folder, runtime files, license, readme, changelog; no tests, tooling, saved variables, secrets. Reproducible build, manifest, SHA-256, fresh-install validation.
- Release workflow: protected environment `curseforge-release` with required reviewer, read-only default token, release-scoped write permission only in the release job. CurseForge project ID in a repository variable, API token in a secret; both absent means the job produces the zip and manual instructions and stops. Game version ID is read from the CurseForge game versions endpoint and matched to the exact tested client build.
- No browser login automation for CurseForge.

## CI/CD and observability (§19)

Pipeline stages for M6 (additions to what M0-M1 CI already runs): locked restore, generated-proxy drift check, server and web build, executable specs on real SQLite, lint and typecheck, Playwright on core routes at 1440/1024/390, Lua lint and addon contract tests, secret scan, license check, SBOM, artifact build with checksums, Linux and Windows connector path matrix. Untrusted PRs get no privileged workflow. Third-party actions pinned.

Observability: structured local logs with correlation ids, provider metrics (latency, failures, snapshot age), import status, observer lag, job status, market DB disk usage, addon schema state. No remote telemetry by default. Optional opt-in crash reporting with preview and redaction is a later slice.

## Data sources, provenance and rights

- The source policy matrix (provider, use, terms review date, retention rule, attribution, redistribution) becomes a repo file and a Settings view. Unknown terms: automatic long-term ingestion disabled, link-out and manual import only (§9.4).
- Release site screenshots are demo data, labeled.
- No Blizzard client assets or third-party icons without rights. Original abstract icons; trademark notice; no implied affiliation.
- Backups contain restricted provider data only if its policy allows retention in backups; otherwise they exclude those tables and say so.

## Acceptance criteria (mapped to §18.1)

| ID | M6 behaviour |
| --- | --- |
| A01 | Clean machine, fresh package: demo and onboarding work with no key. |
| A07 | Malicious Lua, nested bomb, symlink escape rejected in the release build (regression run on release artifact). |
| A20 | Paired device of workspace B cannot read workspace A through API, export or any later tool. |
| A23 | Delete workspace removes scoped data via the documented procedure; WoW state untouched; verified by query. |
| A24 | Stop, start, reboot, backup and restore: domain state and analytics consistent; no MongoDB dependency. |
| A25 | Addon CI package has only the intended folder; no personal data or secrets; hashes and test report attached. |
| A26 | Missing CurseForge credentials or project: zip and manual instructions; no false publication. |
| A27 | Fresh clean-checkout build: locked dependencies, generated proxies, tests pass. |
| A28 | Core screens usable at 390 px and keyboard only. |
| A29 | Provider terms change or TTL expiry: capability disabled, restricted data evicted, none retained in append-only facts. |
| A30 | Demo isolated in packaged build. |

Proposed additions:

| ID | Given/When | Then |
| --- | --- | --- |
| A36 | Restore a backup made by an older app version | Migrates or refuses with a clear message; never partial restore |
| A37 | Pairing code reused or expired | Rejected; no device created |
| A38 | Request to the local server with a foreign Host or Origin header | Rejected |
| A39 | Support bundle created | Contains no tokens, account alias, raw paths or player names; preview matches content |

## Risks

| Risk | Mitigation |
| --- | --- |
| No supported native Chronicle kernel binary | Ship tested Compose path and honest prerequisite; no "one click" claim (§14.2, §23). |
| Chronicle cannot erase single events | Full-workspace delete and recreate; keep PII out of events; test the procedure. |
| Backup consistency with SQLite WAL | Use the SQLite online backup API or quiesce writes; verify restore in a spec. |
| Real-client test not possible for a release | Ship developer-only artifact; do not label the addon compatible. |
| CurseForge game version ID or approval missing | Release gate; manual instructions; no invented project ID. |
| Windows CI deferred in M0-M1 | Add Windows matrix for connector paths in this milestone. |
| Security review finds a blocking issue | Blocks publication, not local development (§17). |

## Ordered slice backlog

1. `Settings/SourcePolicies/ViewSourcePolicies`: repo matrix file, query, Settings > Sources view; unknown terms disable ingestion flag.
2. `Settings/Diagnostics/SystemHealth`: checks, redacted logs, support bundle with preview (A39).
3. `Workspaces/Hardening/LoopbackGuard`: Host/Origin/CSRF/session credential (A38), as middleware with specs.
4. `Workspaces/Data/CreateBackup` and `RestoreBackup`: consistent archive, compatibility check, spec on real SQLite (A24, A36).
5. `Workspaces/Data/ExportWorkspaceData`: owner export of owned data only, respecting provider rights.
6. `Workspaces/Data/DeleteWorkspace`: wizard, procedure, verification spec (A23).
7. `Workspaces/Devices/PairDevice`, `RotateDeviceToken`, `RevokeDevice`: self-hosted pairing, device list (A20, A37).
8. `Distribution/SelfHosted/ComposePackage`: pinned images, env example, health checks, docs, restart test.
9. `Distribution/Local/LocalPackage`: Windows x64 then Linux x64, clean-machine test, checksums.
10. `Distribution/Addon/AddonPackage`: reproducible zip, contents check, fresh install test (A25).
11. `Distribution/Addon/CurseForgeRelease`: gated workflow, manual-instructions fallback (A26). Needs human setup.
12. `Distribution/Site/ReleaseSite`: static site, download matrix, privacy, FAQ, known issues.
13. `Distribution/Quality/PlaywrightCoreRoutes` and Windows CI matrix.
14. `Distribution/Security/SecurityReview`: threat-model walkthrough against §17 list, findings recorded, blockers listed.
15. `Settings/About/ReleaseChannel`: channel selection, version/compat display.
