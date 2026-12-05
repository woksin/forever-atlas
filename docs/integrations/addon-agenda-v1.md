# Cached addon Agenda, schema 1

The companion's **Agenda → Addon agenda export** downloads `agenda.json` for one character imported from Forever Atlas SavedVariables. Supply the exact key under `ForeverAtlasDB.characters`, not the character name. The app matches its digest to the last addon import and requires a known game build. Demo characters cannot be exported.

## JSON from the app

`POST /api/agenda/export/upcoming` takes `workspaceId`, `characterId` (the app's roster ID), and `characterKey` (the local addon key). It returns the following schema as a no-store JSON download or refuses the export. The example shows the shape, not a usable cache:

```json
{
  "schema": 1,
  "generatedAt": 1785000000,
  "expiresAt": 1785021600,
  "scope": {
    "workspaceId": "11111111-1111-4111-8111-111111111111",
    "accountAlias": "example-local-account-token",
    "characterKey": "example-local-character-key",
    "market": "agenda",
    "build": "example-build"
  },
  "items": [
    { "kind": "reminder", "label": "Check the bank", "at": 1785003600, "status": "upcoming", "source": "Manual reminder" }
  ]
}
```

All three times are integer Unix seconds (UTC). The app sets `expiresAt` six hours after `generatedAt` and includes at most 200 rows, earliest first. Each `at` is after generation; an item can fall after the cache's expiry. Empty `items` is valid. Labels (up to 180 UTF-16 code units) and provenance labels in `source` (up to 120) are plain text; unsafe formatting and WoW markup delimiters are not supported. Status describes the record at export, not what the client currently observes.

| `kind` | `status` | Basis |
| --- | --- | --- |
| `profession-cooldown` | `not-ready` | Recorded Agenda or Professions cooldown, using the effective date when an explicit shared group holds the timer. |
| `lockout-reset` | `locked` | Only a recorded `resetsAt` on an observed locked or extended instance. Source is the import provenance when available. |
| `mail-expiry` | `upcoming`, `stale` | Dated rows from the last mailbox observation with attachments or money. Partial and stale snapshots are labelled; mail can change without another observation. |
| `reminder` | `upcoming`, `snoozed` | Incomplete reminder, at the later of its due and snooze times. |
| `gold-goal` | `scheduled` | Stated deadline on a non-closed goal. This status does not judge progress. |

Workspace-wide reminders and goals are included for the selected character and labelled as workspace entries. Other characters' entries are excluded. No reset schedule fixture, guessed reset, undated entry, mail text or mail sender is exported. The download and generated file contain private identifiers and may contain manually entered labels; do not share or package them.

## Connector and addon handoff

Use `Connector write-agenda --from <relative-json>`. Set `agendaInputRoot` to the approved absolute input directory and `agendaScope` to the exact `scope` object above from your own export, including the `agenda` sentinel in `market` (there is no market lookup). As with [Today](connector.md#generated-recommendations), set `workspaceId`, `wowRoots` and `addonDirectory` to the paired workspace and the approved installed `ForeverAtlas` directory. The installed TOC must declare `Generated/Agenda.lua`.

Connector accepts schema 1 JSON up to 256 KiB only. It requires the configured scope and workspace to match exactly, generation at or before now, and unexpired data with a lifetime no longer than seven days. It writes at most 1 MiB to `Generated/Agenda.lua` by atomic replacement using the same confined paths and escaped Lua byte literals as Today. The file is a single `ForeverAtlasAgenda = { ... }` assignment with the same names and records as the JSON. The packaged stub is `ForeverAtlasAgenda = { schema = 1 }`. This command does not write SavedVariables or `Generated/Recommendations.lua` and does not contact the app or reload the client.

Reload manually and open **Agenda** via `/fatlas`. The addon checks the active local account token, live character key, exact game build and current clock before showing cached rows. It labels the generation time and renders times using the client's local date formatter, with a UTC epoch-seconds fallback. Invalid, unmatched, not-yet-valid, expired and absent caches are unavailable in the tab. Settings can enable one login notice for the next 24 hours; it counts only future, non-stale rows in the matching cache. This is off by default. There is no delivery receipt or background sync. The write–reload–display flow is unverified in a live Forever client.

On explicit request, `/atlas due [character]` (or `/fatlas due [character]`) lists up to three still-future dates in the installed export and shows its age. Omit the name to match the live character key, or supply a unique name from the active account's local SavedVariables to match that character key instead. The account token and live game build must still match. The command can show expired exports marked **stale**, with a prompt to refresh in the app; it does not make them available in the tab, broker feed or login notice. No format or SavedVariables changes are needed.
