# 0204 — Scope Agenda cache v2 to the imported account and build

## Context

Agenda v1 contains one character's upcoming dates. It cannot power the B-351 login checklist or the B-352 cross-alt tooltip. The addon must not fetch advice, infer identity from character names, or interpret missing evidence as live game state.

## Decision

- Keep the Agenda route, Connector command, file name and pairing scope. Write schema 2 from the app; retain v1 readers in Connector and the addon. Keep the packaged empty v1 stub.
- Build a bounded roster of active, non-demo characters from the selected workspace, addon account token and exact game build. Export display names, existing character-key digests and checklist rows, not alt raw keys. Require the live account and build and a listed current character key digest before exposing the overview. Keep the Agenda tab, explicit due command and login panel character-scoped.
- Compose the B-329 checks on export from imported Agenda, durability, bag capacity and Today evidence. Cache generation and observation times have different meanings; carry both, and label stale or undated evidence. No new event, projection, live observation or gameplay action is needed.
- Retain the 200-row, 256 KiB JSON and 1 MiB Lua limits. Reserve at most 100 rows for checklists (up to eight per character), leaving at least 100 for dates. Connector validates before using its existing confined atomic writer.
- Replace the old opt-in Agenda chat count with a separate opt-in panel setting, off by default even for users of the old notice. Both minimap launchers and the B-339 data feed use one tooltip, showing the next five eligible v2 dates. The feed keeps the 24-hour count and the existing fallback to cached Today suggestions. Raid prep's separate notice is unchanged.

## Consequences

The cache now contains private alt names, digests and potentially manually entered labels; keep it local. Enabling the panel does not enable chat, and the cache is refreshed only by the companion/Connector and then loaded by a manual reload or login. Clients lacking the bit operations required for digest matching reject v2 rather than matching by name. No live Forever or broker display validation was performed. See the [Agenda wire contract](../integrations/addon-agenda-v1.md).
