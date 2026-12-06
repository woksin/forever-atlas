# ADR 0339: Keep encounter prep notes by game build

**Status:** Implemented, unverified (B-537)

## Decision

- Raid prep has a private note book for player-entered raid or dungeon names, boss names, exact game builds and plain text. The workspace owns the notes, not a character or scheduled run. A trimmed, case-insensitive instance/boss/build key identifies each note: a save edits that build and a different build keeps a separate version. No encounter catalog, demo notes or mechanics are bundled. The book holds at most 100 notes, with names capped at 96 characters, the build at 40 and the text at 1,000.
- The group-run card matches the selected instance and a plan's known build. If the run has no known build, it labels the uncertainty and shows the build on every matching note. The raid prep checklist uses its linked plan. Search matches instance, boss, build and note text (`boss:` narrows to notes); hits show only the boss and scope and open the corresponding note in raid prep.
- Save and remove are workspace events and undo checks the current version and book limit before compensating. Erasure owns both events. Private backups restore validated, unique entries; merge offers only new keys and guards the destination note book while writing. It never overwrites a destination version.
- The existing private Agenda export offers **one optional note** for the selected character's latest imported build. The app exports a single 120-character plain-text excerpt with instance and boss context, not the full note. The [Agenda v2 cache](0204-addon-agenda-cache-v2.md) adds one validated optional field so the [compact panel](0321-addon-compact-panel.md) can show it without making it a dated Agenda row or checklist action. Existing exports without the field still work; selected-note exports need the updated Connector and addon 0.2.18. The panel shows the note only with a current, matching cache and never sends it in game, adds an alert or starts a timer.

## Verification

Build, generated proxies, specs, browser behavior, Connector round-trip and Lua/client behavior remain unverified.
