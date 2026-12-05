# Outfitter gear sets

In **Progression → Gear**, pick a character and use **Import gear sets** to choose that character's `Outfitter.lua` from `WTF/Account/<account>/<realm>/<character>/SavedVariables`. Atlas shows a preview first and imports only after you confirm. The file does not name its character, so the outfits are stored for the character you picked. Importing replaces that character's Outfitter sets and leaves its [ItemRack](itemrack.md) sets alone. Demo characters cannot receive an import.

## Source and licence

Verified against [`gogo1951/Outfitter`, commit `a21acea1fb1be3ccd37fcbcaee9973a321862283`](https://github.com/gogo1951/Outfitter/tree/a21acea1fb1be3ccd37fcbcaee9973a321862283), TOC version 5.5.3.15, whose TOC lists the Classic Era interface. Its `LICENSE` is MIT. The source was read only; Atlas includes no Outfitter code or assets. Other distributions of Outfitter were not compared, and the pinned commit is not a tagged release.

## Fields read

`Outfitter.toc` declares `gOutfitter_Settings` as the only per-character saved variable.

| Field | Meaning | Use |
|---|---|---|
| `gOutfitter_Settings.Version` | Settings format. The pinned source writes 22 and upgrades older files when the addon loads. | Must be 22. Any other value is refused: log in once with a current Outfitter and choose the file again. |
| `…Outfits[category][n]` | Outfits grouped by category, each group a list. | Every outfit in every category is read. The category is not kept. |
| `…[n].Name` | The outfit name. | Set name. |
| `…[n].StoredInEM` | True when the outfit lives in the game's equipment manager; the pinned source creates such outfits with an empty `Items` table. | The outfit is skipped and counted in the preview. |
| `…[n].Items[slotName].Code` | The item id for the slot. `0` means the outfit leaves the slot empty. A slot the outfit does not change has no key. | Item id, or an intentionally empty slot. |

Slot names are mapped to the client's inventory slot numbers: `HeadSlot` 1, `NeckSlot` 2, `ShoulderSlot` 3, `ShirtSlot` 4, `ChestSlot` 5, `WaistSlot` 6, `LegsSlot` 7, `FeetSlot` 8, `WristSlot` 9, `HandsSlot` 10, `Finger0Slot` 11, `Finger1Slot` 12, `Trinket0Slot` 13, `Trinket1Slot` 14, `BackSlot` 15, `MainHandSlot` 16, `SecondaryHandSlot` 17, `RangedSlot` 18, `TabardSlot` 19. Any other slot name is skipped and counted. The pinned source clears `AmmoSlot` on outfits, so Atlas does not map it.

Everything else is ignored: `SubCode`, `EnchantCode`, the jewel codes, `UniqueID`, the item `Name`, scripts, key bindings, the outfit stack, and the account-wide `gOutfitter_GlobalSettings`.

## Limits

- The file records no time for an outfit. Atlas keeps the import time and shows the saved time as unknown.
- At most 200 outfits per file, with names of at most 64 characters. Two outfits may share a name; both are kept.
- The file is parsed as literal Lua data with the shared bounded parser (16 MiB). Nothing in it is executed.
- Not built, tested or verified against a file written by a live client.
