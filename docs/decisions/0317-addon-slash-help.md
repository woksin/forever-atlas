# ADR 0317: Share the addon command registry with Settings

Status: Accepted, unverified (B-522).

## Decision

Use one ordered registry to dispatch the existing slash commands and produce their one-line help in chat and Settings. Display the canonical `/fatlas` spelling in both English and Norwegian Bokmål. Keep the existing collision checks and share the handler with `/atlas` only when that alias is unclaimed; introduce no new slash prefix.

Mark `due [character]` as requiring a cached Agenda export. The flag describes the requirement, not a new cache check: `due` still validates the selected character and export and reports stale or missing data as before. No other command requires a companion export.

For an unknown command, suggest the nearest subcommand within two insertions, deletions or substitutions. Break ties in registry order and never dispatch a suggestion. Inputs outside the threshold point to `/fatlas help`.

Keep the existing minimap launcher and Agenda login panel controls in Settings. The B-339 LibDataBroker feed registers only if the library is available and has no existing addon setting, so this change does not add a feed toggle or change registration. There are no new protected actions, saved settings or export schema changes.

## Verification

Lua 5.1 syntax, addon packaging and live Forever verification are pending. In the client, verify both locales, Settings layout, close and unrelated typos, the unclaimed and occupied `/atlas` cases, and `due` with and without an installed cache.
