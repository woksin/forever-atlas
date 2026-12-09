# 0327. Player-authored farm route versions

Status: accepted (B-531). Implemented, unverified.

## Context

The Farming Lab already has a session journal, the synthetic route catalog, GatherMate data and separate place notes. A player's route needs to work without any of those supplying a definition or an estimate. Rewriting a definition must not change the route a historical session says it followed.

## Decision

- Keep a workspace-scoped book of up to 100 immutable versions (at most 20 per route). Each version carries the player-entered build, start and end, ordered zone or waypoint text, and optional requirements, travel/prep estimate, reset cap and risk notes. A community estimate is a candidate test with a source and date; it never contributes to measured results. There are no seeded player routes, inferred coordinates or actions in the game.
- Store each session's optional version link on the session stream. Only own-character, non-sample sessions in the workspace can link. Show the rated count out of all finished linked sessions, median and personal best realized copper/hour per version. Only sessions with recorded cash and at least one active minute are rated. Rates and the median round to whole copper; missing rates remain unknown. Candidate claims, sample sessions, unsold loot and passive coin observations do not contribute.
- Undo a route save by restoring the previous current pointer (or withdrawing the route's current version on the first save). Keep immutable versions and all existing session links. Undoing a link restores the earlier link only while the session and referenced version are still available and not superseded.
- A standalone schema-1 JSON file is a definition only: at most 64 KiB, previewed as data and confirmed as a new route. It has no workspace IDs, sessions or measurements. Treat source and location fields as plain text; never fetch a source or execute content from the file.
- Private workspace backups carry version history and exact session links. Restore history before sessions. The add-only merge retains destination histories when IDs conflict; a session can link to an accepted version or the exact same version already held, not merely a matching ID. If that version was omitted, restore the session without the link and report the omission. Use workspace and session source ownership for erasure.

## Consequences

Changing a build means another version, whose results start unknown. Players can reuse an older definition, compare per-version records, or correct a session's link. Waypoints are text for the player, not typed map coordinates suitable for B-503's TomTom cache; the addon, cache and place note formats are unchanged. Build, generated proxies, replay, undo, backup round-trip and browser behavior are unverified.
