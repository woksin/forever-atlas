# ItemRack gear sets

In **Progression → Gear**, pick a character and use **Import gear sets** to choose that character's `ItemRack.lua` from `WTF/Account/<account>/<realm>/<character>/SavedVariables`. Atlas shows a preview first and imports only after you confirm. The file does not name its character, so the sets are stored for the character you picked. Importing replaces that character's ItemRack sets and leaves its [Outfitter](outfitter.md) sets alone. Demo characters cannot receive an import.

## Source and licence

Verified against [`Rottenbeer/ItemRack`, tag `4.23`, commit `a36c7fc17a5cf1e2ae2a52d9c8ce2c186126f68e`](https://github.com/Rottenbeer/ItemRack/tree/a36c7fc17a5cf1e2ae2a52d9c8ce2c186126f68e). The pinned repository has no licence file and states no licence in its TOC, README, readme or changelog, so Atlas treats it as All Rights Reserved. The source was read only to learn the format of the player's own saved data. Atlas includes no ItemRack code or assets. The licence shown on the CurseForge listing was not checked.

## Fields read

`ItemRack.toc` declares `ItemRackUser` as the only per-character saved variable. Atlas reads one table from it:

| Field | Meaning | Use |
|---|---|---|
| `ItemRackUser.Sets[name]` | One set per key. The key is the set name. | Set name. Names that start with `~` are ItemRack's own working sets (`~Unequip`, `~CombatQueue`) and are left out, as ItemRack does in its own lists. |
| `…Sets[name].equip[slot]` | Keys 0 to 19 are the client's inventory slot numbers (0 is ammo). A slot the set does not change has no key. | Slot number. |
| value of `equip[slot]` | The item string without its `item:` prefix, for example `62384:0:4041:…`, optionally followed by `:runeid:<n>`. The number `0` means the set leaves the slot empty. | The leading number is kept as the item id. `0` is kept as an intentionally empty slot. |

Everything else is ignored: a set's other fields (such as `icon`, `old` and `oldset`), the rest of `ItemRackUser`, and the account-wide `ItemRackSettings`, `ItemRackItems` and `ItemRackEvents`. Enchant, suffix, level and rune parts of the item string are dropped, so two items with the same id and different suffixes are the same item to Atlas.

## Limits

- The file records no time for a set. Atlas keeps the import time and shows the saved time as unknown.
- At most 200 sets per file, with names of at most 64 characters. A set or slot that does not match the format above is skipped and counted in the preview.
- The file is parsed as literal Lua data with the shared bounded parser (16 MiB). Nothing in it is executed.
- Not built, tested or verified against a file written by a live client.
