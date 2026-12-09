# 0152 — Cache alt holdings for item tooltips

## Status

Accepted. Not built, tested, or verified in a live client on this track.

## Context

Players without an alt inventory addon want to see recent observations of an item's holdings on their other characters. The game cannot see the app's holdings or read a fresh export on demand. The tooltip must not imply live stock or add a competing line when another inventory addon is loaded.

## Decision

- In Inventory, export the selected character's account from a non-demo workspace. Require that character's exact local key and a Forever Atlas SavedVariables import. Include only other characters on the same imported account and current workspace roster. Reuse the holdings snapshot's bags, bank, mail and auction quantities without inferring missing evidence.
- Use the scoped JSON → Connector `write-also-on` (or [opt-in sync](0145-connector-cache-refresh.md)) → TOC-listed `Generated/AlsoOn.lua` path from [ADR 0149](0149-addon-sell-hints.md). Keep the release fallback empty. The account provides the holdings; the selected character and game build bind the file to its intended login. No events, SavedVariables changes or live reads of another addon's data.
- In item tooltips, require live account, character and build to match. Filter out the current character and defer to known alt-inventory addons through the existing coexistence detector. Show only recent counts with an age, in English and Norwegian Bokmål, and honor the stock tooltip setting. There are no gameplay actions.

## Consequences

The export caps eight characters and 100 distinct items; the tooltip shows at most four characters per item. The cache and individual observations age out after 24 hours. Missing or capped data stays unknown, and a copied export does not become fresher. Switching characters requires that character's own export; loading a cache requires manual login or reload. See the [wire contract](../integrations/addon-generated-data-v1.md#alt-holdings-cache).
