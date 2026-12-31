# Troubleshooting and FAQ

More detail for the Docker stack is in [operations troubleshooting](../operations/troubleshooting.md).

## Problems

| Symptom | What to check |
| --- | --- |
| `http://localhost:5000` shows no app when running from source | Build the frontend first: `corepack enable`, then `(cd ForeverAtlas && yarn install --immutable && yarn build)`, then restart |
| The app does not load (Docker bundle) | Run `docker compose ps` and `docker compose logs --tail=100 app chronicle`. `/alive` shows the process is up; `/health` also needs Chronicle healthy. Check storage permissions, certificate expiry and passwords. Do not disable certificate validation |
| "Host" error in the browser | Use `localhost` or `127.0.0.1`. Do not widen `AllowedHosts` |
| Port already in use | Change `FA_PORT` in `.env`; keep it on loopback |
| Import does not appear | Check you are in the right workspace. Confirm free disk and that the event store and sink are in the same writable volume. A healthy status does not prove read models are caught up; wait and refresh |
| A page or panel says it could not load | Right after you create a workspace its storage needs a few seconds; pages wait for it on their own. Otherwise, select **Try again**. It reads everything on the page again, so save what you have typed first. If it keeps failing, restart Atlas and check `/health` |
| "No new data" after playing | The client writes SavedVariables only at logout or `/reload`. Re-run `/fatlas export`, log out or reload, then import again. Re-importing the same generation is a no-op |
| Import is flagged as the same generation | Nothing changed in the addon export. Play, observe again, then export |
| A section shows unknown or partial | The window was not opened, the addon category is off, or the client API is unavailable. Open the bank, mailbox, professions, raid info or auction owner view, then check `/settings/coverage` |
| Addon does not load | Confirm the path `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc` and that the addon is enabled in the addon list. The candidate TOC interface number is unverified for Forever |
| Generated cache shows unavailable | It expired, or its account, character or build does not match. Re-export, run the `write-*` command, then reload manually |
| `connector` rejects my config | `appUrl` must be a literal loopback address; paths must be relative to an absolute root; no symlinks. Use `doctor`. Syndicator and BagSync files are not sync sources: import them in the app |
| Sync paused on a conflict | Two sources report the same character name. Review and confirm the right source in the app |
| Old database will not open | Check bundle and backup versions and the encryption certificate. Restore into a fresh project; do not reset the old volume |
| Prices look off or invented | You may be on the fixture source. Fixture items are labelled; check the Sources tab. No verified live source exists |
| A group page or the readiness card is missing or empty | These need a real workspace, not the demo one |
| Everything says demo or sample | You are in the demo workspace; switch workspace in the switcher |

## FAQ

**Does it need my Blizzard login?** No.

**Is it live?** No. It is a snapshot taken when the client saves.

**Does the addon play for me?** No. Helpers highlight or copy only. You buy, sell, post and mail yourself.

**Can I use it without the addon?** Yes, for demo data, manual entries, and imports from supported third-party addons (Alts Forever, Syndicator, BagSync, DataStore and others, each with a preview).

**Is my data sent anywhere?** Not unless you enable an AI provider, an MCP client or a price provider. See [Privacy](privacy.md).

**Is a Windows or macOS install available?** Not natively. See [limitations](limitations.md).

**How do I share a bug report safely?** Use Settings → Diagnostics, read the preview, and share that. Never attach `.env`, SQLite files, backups, `docker inspect` output or SavedVariables. Vulnerabilities go to the [private security channel](https://github.com/woksin/forever-atlas/security), never a public issue.

**How do I back up?** See [Backups](features.md#backups).
