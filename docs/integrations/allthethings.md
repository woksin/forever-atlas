# AllTheThings collections

Atlas can read collection caches from a user-selected, account-level `WTF/Account/<account>/SavedVariables/AllTheThings.lua` file. The contract is the MIT-licensed [`ATTWoWAddon/AllTheThings@ee629c531431370afd0dc8b3d0b69dc4d0690f0c`](https://github.com/ATTWoWAddon/AllTheThings/tree/ee629c531431370afd0dc8b3d0b69dc4d0690f0c) source for Era and Forever, not all releases of ATT. It was verified from source, not from a live client or a real user's save.

1. Log out or reload so the game writes SavedVariables. In a non-demo workspace, open **Guide → AllTheThings collections**.
2. Enter a local account alias, not your account name or credentials. Keep the alias exactly the same (including case) for each file from the same account.
3. Choose `AllTheThings.lua` and review the account and character counts. Preview does not import. Confirm to display this snapshot for the alias. An identical file imported under the same alias is a no-op. A different file replaces the displayed snapshot, so choose the most recent copy yourself.

Atlas reads `ATTAccountWideData[category][id]` and `ATTCharacterData[GUID][category][id]` for `BattlePets`, `Factions`, `FlightPaths`, `Mounts`, `Quests`, `Spells` and `Toys`. Character labels come from `.name` and `.realm`; optional `.TimeStamps[category]` is ATT's character-cache update time. Atlas separately shows its import time for the snapshot. The older `ATTClassicAD` layout and the per-character settings file are not supported.

Expand a category to see the saved collected IDs. Account counts can overlap character counts. An absent character, category or ID does not prove non-collection, and an empty category means only that the file reports no collected IDs in that cache. Atlas does not cross-link to mount journal observations, change goals, infer percentages or use the ATT catalog.

The file must be literal UTF-8 Lua, at most 16 MiB. [ADR 0105](../decisions/0105-att-collection-observations.md) lists the exact fields, accepted markers and parser limits.

## Item sources and drops (B-322)

Atlas does not bundle an ATT item-source database. The addon code is MIT at the pin above, but the Forever database includes item-to-creature links sourced from Wowhead, and redistribution rights for the proposed extract were not established. This does not affect collection imports. See [ADR 0110](../decisions/0110-att-item-source-licence.md) for the evidence and what would unblock the lookup.
