# 0105 — Import AllTheThings collection observations, not its catalog

Status: accepted for B-320's adapter slice; source-inspected only.

## Pin and client

Pin [`ATTWoWAddon/AllTheThings@ee629c531431370afd0dc8b3d0b69dc4d0690f0c`](https://github.com/ATTWoWAddon/AllTheThings/tree/ee629c531431370afd0dc8b3d0b69dc4d0690f0c). Its root [LICENSE](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/LICENSE) is MIT. This is a multi-client source tree: [AllTheThings.toc](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/AllTheThings.toc) includes interface `11509` (Era) and `16001` (Forever), with separate `wowhack` database load rules. [WoW API Wrappers.lua](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/src/WoW%20API%20Wrappers.lua) defines `IsForever` for interfaces `16001` through `19999`. This verifies source intent, not behavior on a live client. The save has no reliable top-level revision marker; the pin names the layout we interpret, not a version asserted by the file.

## SavedVariables contract

[AllTheThings.lua](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/AllTheThings.lua) uses `ATTCharacterData[app.GUID]` and `ATTAccountWideData` from the TOC's account-level declarations. `AllTheThingsSettingsPerCharacter` is a different file/scope. This revision does not declare `ATTClassicAD`. `AllTheThingsAD` is not the collection source.

| Path | Interpretation |
| --- | --- |
| `ATTCharacterData[GUID]` | Character cache keyed by ATT's character GUID. Keep it within the ATT account; do not match it to a roster character or infer account data from it. |
| `ATTCharacterData[GUID].name`, `.realm` | Optional display labels assigned from `GetUnitName("player")` and `GetRealmName()`. The top-level character key is authoritative, not the optional `.guid` mirror. |
| `ATTCharacterData[GUID].TimeStamps[category]` | Optional Unix seconds for ATT's last cache update. This is not an item acquisition time or a file write time. |
| `ATTCharacterData[GUID][category][id]` | Per-character cache keyed by numeric ID. |
| `ATTAccountWideData[category][id]` | ATT's account cache keyed by numeric ID; can include collection via a character. No account cache timestamp is read. |

Supported category keys and ID domains (exact saved names): `BattlePets` (`speciesID`), `Factions` (`factionID`), `FlightPaths` (`flightpathID`), `Mounts` (`mountID`, a spell ID on the relevant clients), `Quests` (`questID`), `Spells` (spell/recipe cache IDs), `Toys` (`toyID`). See the respective pinned [`src/Classes`](https://github.com/ATTWoWAddon/AllTheThings/tree/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/src/Classes) scripts, including `Classic/Mounts & Battle Pets.lua` (Era) and `Mount.lua` / `BattlePet.lua` (Forever). [Collection.lua](https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/src/Modules/Collection.lua) writes numeric `1` for collection and account `2` for character-derived collection; its timestamp hooks update character caches. The reader counts `1` or Boolean `true` in either scope and also `2` in the account scope. It ignores `false`, `nil` and character `2` (the pinned quest code clears inaccurate character `2`), and rejects other markers in supported tables. Tables must use unique positive 32-bit integer IDs. Present empty tables are displayed as zero observed; absent tables are unknown. No other SavedVariables or category fields are imported.

## Import and retention

Preview reads literal Lua without executing it. It accepts at most 16 MiB of UTF-8, depth 32, 500,000 total Lua entries, 100,000 entries per table, 200 ATT characters and 75,000 entries across supported category maps. Confirmation reparses the chosen file. File contents are not audited or stored; the events hold only the normalized observations and receipt, not settings, paths or catalog data.

The user enters a non-credential account alias because the file does not provide a stable account ID. A workspace and exact trimmed alias identify the ATT account. A workspace, alias and SHA-256 of the decoded file identify the receipt. Confirming the same file for that alias is a no-op, including after importing another snapshot. A distinct file for the alias replaces the displayed snapshot in import order, even if its underlying data is older. Character keys are scoped to the ATT account; counts are not summed across scopes. Chronicle records when Atlas observed the file and replays the same replacement order. Workspace removal removes the receipt and current view from reads, not from the event log.

Observations do not establish item identity outside ATT, percentages, availability or user goals. No catalog, IDs-to-names mapping, or data extracted from ATT's packaged databases ships in this slice. Catalog evaluation remains open.
