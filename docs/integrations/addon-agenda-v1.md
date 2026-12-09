# Cached addon Agenda, schemas 1 and 2

The companion's **Agenda → Addon agenda export** writes schema 2. Supply the exact key under `ForeverAtlasDB.characters`, not the character name. The app verifies the key against the last addon import and requires a known game build. A v2 export includes active, non-demo addon characters from the same workspace, account token and exact build as the selected character.

## JSON from the app

`POST /api/agenda/export/upcoming` takes `workspaceId`, `characterId` (the app's roster ID), `characterKey` (the local addon key), and optional `repairThreshold` (0–100, default 25; the manual download uses the app's equipment preference). It returns a no-store JSON download or refuses the export. This example shows the shape, not a usable cache:

```json
{
  "schema": 2,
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
    { "kind": "reminder", "label": "Check the bank", "at": 1785003600, "status": "upcoming", "source": "Manual reminder", "characterDigest": "0123456789abcdef0123456789abcdef", "evidenceAt": 1784998800 }
  ],
  "characters": [
    { "digest": "0123456789abcdef0123456789abcdef", "name": "Aelindra", "checklist": [
      { "kind": "bags", "stale": false, "evidenceAt": 1784998800, "free": 2, "total": 64 }
    ] }
  ]
}
```

Times are integer Unix seconds (UTC). The app sets `expiresAt` six hours after `generatedAt`. Each date `at` is after generation and can fall after cache expiry. Dates are ordered earliest first; when the cap is reached, stale dates are trimmed before other dates. `evidenceAt`, when known, is the timestamp of the record or observation, no later than `generatedAt`. Omission means unknown. Empty `items` and `checklist` arrays are valid and do not establish that the character has nothing to do.

`characters` lists up to 200 distinct entries. Each digest is the first 32 lowercase hex characters of SHA-256 over the UTF-8 local key, as used by the SavedVariables normalizer. The paired character's digest must be included. `items[].characterDigest` references this list, except for workspace-wide reminders and goals, which omit the digest. The app never adds raw alt keys to the roster list.

| Date `kind` | `status` | Basis |
| --- | --- | --- |
| `profession-cooldown` | `not-ready` | Recorded Agenda or Professions cooldown, using the effective date when an explicit shared group holds the timer. |
| `lockout-reset` | `locked` | A recorded `resetsAt` on an observed locked or extended instance. |
| `timer-due` (v2 only) | `not-ready` | Other manually recorded Agenda timer. |
| `mail-expiry` | `upcoming`, `stale` | Dated rows with attachments or money from the last mailbox observation. Partial and stale snapshots are labelled. |
| `reminder` | `upcoming`, `snoozed` | Incomplete reminder, at the later of its due and snooze times. |
| `gold-goal` | `scheduled` | Stated deadline on a non-closed goal; this status does not judge progress. |

Checklist rows have required `kind` and `stale`, optional `evidenceAt`, and a kind-specific payload. `mail` has the recorded earliest expiry `at`; `bags` has integer `free` and `total` (complete capacity, excluding keyring); `bags-unknown` and `repair` carry no other fields. `cooldown`, `cooldown-inferred`, `timer`, `timer-inferred`, `reminder`, `today`, and `today-verify` carry a `label`. These are read-only checks, not completed activities. The app excludes demo Today evidence and uses the default market for up to three Today picks per character. Labels are plain text (up to 180 UTF-16 code units, or 120 for character names and `source`); unsafe formatting and WoW markup delimiters are unsupported. No guessed dates, mail text or sender is exported.

The total budget is 200 date and checklist rows combined, with up to eight checklist rows per character and 100 overall. The JSON limit stays 256 KiB and the generated Lua file limit stays 1 MiB. Names, identifiers, and manually entered labels are private; do not share or package these files.

## Connector and addon handoff

Update both Connector and the addon to versions that accept schema 2, then use `Connector write-agenda --from <relative-json>`. Set `agendaInputRoot` to the approved absolute input directory and `agendaScope` to the exact `scope` from your export, including the `agenda` sentinel in `market`. Set `workspaceId`, `wowRoots` and `addonDirectory` to the paired workspace and approved installation. The installed TOC must declare `Generated/Agenda.lua`. The Connector may also refresh this file during [configured sync](connector.md#refresh-generated-caches-during-sync).

Connector accepts schema 1 or 2, enforces the paired scope and current timestamps with a lifetime of at most seven days, and replaces `Generated/Agenda.lua` atomically using confined paths and escaped Lua byte literals. The file is a single `ForeverAtlasAgenda = { ... }` assignment with the JSON fields. The packaged stub remains `ForeverAtlasAgenda = { schema = 1 }`. Neither cache format is stored in SavedVariables. Schema 1 has the same header and dates without `characterDigest` or `evidenceAt`, no `characters` or checklist, and remains single-character.

Reload manually. The addon matches the active account token, exact live build and character: exact key in v1, listed digest in v2. The Agenda tab shows current-character and workspace dates. `/atlas due [character]` or `/fatlas due [character]` lists up to three future dates; a named character must resolve to a unique local SavedVariables key. That explicit command may show expired dates marked stale. The opt-in login panel shows the matched character's next-24-hour timers and mail, checklist and cache age; expired data shows only a stale refresh notice. The minimap and **Forever Atlas** broker tooltip show the next five eligible v2 dates with character, time and evidence age; the broker text counts non-stale dates within 24 hours. With v1, hover shows up to three single-character dates in that window. Missing or incompatible caches do not supply dates or counts. Live Forever and broker behavior are unverified.
