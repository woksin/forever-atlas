# Forever Atlas privacy notice

The single-machine developer preview is intended to run locally. The optional addon records supported observations in World of Warcraft SavedVariables. You choose what to import into the app. Depending on the export, the app may process character and realm names, account/workspace labels, inventories, profession information, and observed game activity with timestamps. Demo data is synthetic. We do not ask for your Battle.net password. The addon is not a live stream and does not require the app to be running.

Imports and derived views are stored by your deployment in Chronicle and SQLite. Your backups may include both original app state and derived information. Local administrators, anyone with access to your app's loopback port, and anyone with access to the data or backups may be able to read or change it. Use a trusted computer and do not share exports, databases, secret config, or logs with personal data. Uninstalling the addon, closing the app, and stopping containers do not delete data.

We configure no automatic app telemetry or crash reporting to the developers. If you opt into an exporter, make an external provider request, use GitHub or CurseForge, or share diagnostics, the other service handles that data under its own terms. Review the data before sharing it. The static website has no scripts or analytics; the hosting provider may log requests.

Removing a view or unlinking a source does not prove deletion from the event store or from old backups. The developer preview does not promise per-record erasure. To remove all local app data, stop the stack and identify the intended project's dedicated data volume before deleting it; also remove or expire copies in archives and diagnostics. This does not delete the game's SavedVariables or game-server state. Treat any restore as a potential reintroduction of previously removed data and verify it before reuse.

For security or privacy concerns see the [security policy](security.md).
