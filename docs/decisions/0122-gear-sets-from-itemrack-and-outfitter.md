# 0122 — Gear sets are read from ItemRack and Outfitter per chosen character

**Status:** Accepted; build, tests and live-client verification pending.

Classic Era players commonly keep their equipment sets in ItemRack or Outfitter. Atlas reads both per-character SavedVariables files and keeps, per character, each set's name, its slot → item id pairs and the addon it came from. The formats are documented from pinned upstream source in [ItemRack](../integrations/itemrack.md) and [Outfitter](../integrations/outfitter.md). No addon code is reused.

**The importer picks the character.** Neither file names its character or realm. As with AutoBiographer, the file is imported from the character's page of data (Progression → Gear) into the selected character, after a preview. Atlas does not guess the owner from the folder path, and the Connector does not pick these files up automatically.

**One event replaces one addon's sets.** `GearSetsObserved` is appended to the character's stream and carries every set in the file. The `CharacterGearSets` reducer replaces the sets from that addon and keeps the other addon's. A file with no sets therefore clears that addon's sets, which matches what the player now has in game. Sets from the two addons are never merged, even when they share a name.

**No observation time is invented.** Neither format records when a set was saved. `ObservedAt` is stored as null and shown as unknown; the import time is kept separately and labelled as such.

**Only item ids are kept.** Enchants, random suffixes, gems and runes in the source are dropped. A slot the set explicitly empties is kept as an empty slot; a slot the set does not touch is absent. Slots use the client's inventory slot numbers (0 ammo, 1–19 as in observed equipment).

**The view states what was looked up.** The Gear sets panel resolves each item id against the character's own observed equipment, bags, bank and mail, in that order, and otherwise says "Not found in observed bags/bank". That is a statement about observations, not that the item is lost: it may be on another character, in an unobserved section, or a suffix variant. The panel names the sections that were never observed.

**Sell advice keeps set items.** The Sell advisor ([ADR 0107](0107-market-sell-evidence.md)) treats any stack whose item id is in any imported gear set of the workspace as Keep, with the reason "In gear set <name>". It applies to every character's stacks, because set pieces are often banked on or mailed between characters; when the set belongs to another character the reason names that character. Like the other keep reasons, it protects whole stacks by item id and can over-keep. It does not consume a reserve. The addon Sell cache adds "Gear set" to its compact keep reason.

**Upgrade advisor.** The observed gear upgrade view ([ADR 0112](0112-observed-gear-upgrade-advisor.md)) appends "In gear set <names>" to equipped items and candidates whose id is in one of the selected character's sets. This is composed in the client from the gear set query; scoring is unchanged.

**Export and deletion.** The workspace export adds an optional top-level `gearSets` array keyed by the same character key as the account exports. The schema version stays 2 because the field is additive; portable import does not read it yet, so gear sets do not survive an export and re-import. Workspace deletion removes `CharacterGearSets` with the character stream and also lists the model explicitly.

## Not done

- No Connector discovery or automatic re-import.
- No comparison of set contents with currently equipped gear, no set scoring, and no check that an item can be equipped.
- Outfitter outfits flagged as stored in the game's equipment manager are skipped.
- Gear sets are not restored from a workspace export.
- No specs and no fixtures were added in this track.
