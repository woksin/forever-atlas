# Troubleshooting and local diagnostics

| Symptom | Check |
| --- | --- |
| Port already in use | Change `FA_PORT` in `.env`; keep binding only to loopback. |
| Browser receives a Host error | Use `localhost` or `127.0.0.1`. Do not broaden `AllowedHosts`. |
| App not listening | Check `docker compose ps` and `docker compose logs --tail=100 app chronicle` locally. If images are missing, use the matching bundle's start script. |
| `/alive` works but `/health` fails | The process is running but Chronicle is not reporting `Healthy`. Check Chronicle startup, storage permission, certificate expiry, PFX passwords and the scoped client's settings. Do not disable certificate validation to get past a TLS error. |
| Database is empty or import did not appear | Check the Compose project name and correct workspace. Verify that event storage and sink are in the same writable local volume, there is sufficient free disk, and the read model has caught up. Readiness does not establish that projections are current. |
| Addon has no new data | Check the tested client version in release notes, game-folder selection and the timestamp of the last normal logout/reload. Preview before importing again. |
| Source run stops and says the data is now in a Docker volume | An earlier `chronicle-data/chronicle.db` is present. Follow `chronicle-data/MOVE-CHRONICLE-DATA.txt`; see [Earlier data in the source run](#earlier-data-in-the-source-run). |
| Old database will not open | Check bundle and backup versions, encryption certificates, and restore into a fresh project; do not reset the old volume. |

The app exposes basic liveness (`/alive`) and readiness (`/health`) in the bundle. The readiness check also queries Chronicle's internal listener. Responses provide status only; there is no support-bundle uploader. Container logs are configured as JSON console output. Keep logging at its default level; do not enable EF sensitive-data logging, request bodies, authorization headers, raw Lua, or protocol dumps in a real workspace. Correlate by timestamp, service version, and trace ID if present, not player names.

Before sharing diagnostics, review and redact the full excerpt: remove credentials, connection strings, tokens, paths, character or account names, workspace identifiers, raw imports, and private URLs. Do not attach `.env`, full `docker inspect` or expanded `docker compose config`, SQLite files or backups. JSON formatting is not redaction.

The app uses Cratis OpenTelemetry defaults for ASP.NET Core, HTTP client, runtime and Cratis sources. Aspire supplies an exporter in development. The Compose bundle sets no OTLP destination, and does not enroll users in telemetry or crash reporting. If you explicitly configure an OTLP sink, use one you control with access restrictions, short retention and appropriate redaction; instrumentation may include routes, destination URLs or exception details. There is no public dashboard in the bundle. Provider freshness metrics and observer lag dashboards are not delivered here.

## Earlier data in the source run

The source run (`dotnet run --project ForeverAtlas.Composition`) keeps Chronicle's data in a Docker volume ([ADR 0361](../decisions/0361-chronicle-data-in-a-named-volume.md)). When `chronicle-data/chronicle.db` from an earlier version is present, startup stops until you choose and writes the steps to `chronicle-data/MOVE-CHRONICLE-DATA.txt`. The earlier files are not changed.

To keep the data, make sure the app and its Chronicle container are stopped, then run the copy command from that file. It names the exact files and stops without copying if the volume already has data. It copies each database and its write-ahead log (`-wal`) if present. SQLite rebuilds the shared-memory files (`-shm`). If the copy stops halfway, the volume is incomplete. Remove that volume with `docker volume rm <volume>` and run the command again. Your earlier files are only read.

To start empty, skip the command. If the copy succeeded, or you chose to start empty, create the file `.chronicle-store-choice` in the data folder and start again. Keep the earlier files until you have checked the result.

The volume name depends on where the checkout is. If you move or rename the checkout folder, the app starts with a new, empty volume; the earlier volume still exists under its old name (`docker volume ls`).

`docker volume prune -a` can remove the volume when no container uses it. The bundle's backup script does not cover the source run's volume.

## Diagnostics screen and support bundle

Open Settings > Diagnostics (`/settings/diagnostics`, loopback only). It shows the app version and runtime, Chronicle readiness (whether the app is connected and registered with the Chronicle kernel; it does not show that projections are current), workspace and character counts, the last observation per character (labelled `character-1`, `character-2`, not by name) and recent imports with source version, market source health, the last connector import (a recorded import, not live connection status), whether MCP and AI providers are enabled, and disk use of the app's local data folder (bounded to 5,000 files). A check that cannot be read reports `unavailable`.

The bundle also includes the last Connector own-addon install checks (issue codes and English/Bokmål fix-it steps) and a bounded list of Atlas observer failures by anonymous character label. These are historical reports. An observer failure can explain a gap, but does not mean subsequent captures failed. Raw Lua errors are never saved.

"Preview support bundle" fetches the JSON from the server and shows it. "Download support bundle" saves those same bytes, so what you read is what the file contains. Nothing is uploaded. The server redacts character names, account names and aliases, GUIDs, user folders in file paths, tokens, keys and credentials, provider API keys, URL query strings and notes or free text, and states the redaction ruleset version in the bundle. Saving records only the bundle's size and ruleset version as `DiagnosticsBundleCreated`. Redaction is pattern-based: still read the preview before sharing it. Use container logs as described above for operational detail not included in the bundle.

## Local crash reports

To start recording, turn on **Record crash reports on this device** in Settings → Diagnostics. Reports are off by default and are never uploaded by the app. They include fixed error categories, timestamps and first-party server code locations, not exception messages, browser stacks or request data. Select a report to preview exactly what Copy and Save use. Select **Add to support bundle** for each report you want in the next preview; nothing is attached by default.

The app-scoped store is at `ForeverAtlas/crash-reports/state.json` under the app user's local application data directory. It keeps up to 50 reports for 30 days, within 256 KiB. Turning off capture does not delete previous reports. Use **Delete report** or **Clear all reports** to remove stored reports; workspace deletion does not remove them, and saved copies must be removed separately. The existing logs and configured OpenTelemetry export are independent of this feature.
