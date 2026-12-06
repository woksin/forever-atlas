# ADR 0335: Treat player-defined consumable alternatives as one need

B-540 · Implemented, unverified

## Targets and stock

In Inventory → Restock, the player names a purpose and enters 2–12 distinct item IDs, one item per use. A workspace can have up to 30 groups. Names are bounded and unique, and an item can belong to only one group. Atlas does not infer equivalence, durations, or classifications from the item name or from game data. A group's membership is opt-in; without it, item targets still work as before.

A target for any member refers to that purpose. If several members have targets, the largest applicable quantity wins, not the sum. In Restock, a personal target takes precedence over class or role template targets for that purpose. Assignments, templates and profiles still keep their authored item IDs; editing or removing a group does not rewrite them. Copying Raid Prep requirements to Restock uses the existing group target when it is sufficient and otherwise raises or creates one target.

Stock is evaluated per character, with member counts and evidence age. Raid Prep counts usable observations under the existing freshness and mail policy. Restock and the vendor run use the existing bags and bank rules and label stale evidence. A known sufficient quantity meets the need; incomplete evidence cannot establish a shortfall when the known quantity is insufficient.

## Asks and confirmation

Show the cheapest usable observed market ask across the members, in exact copper per use, with source, character market and age. Only real, fresh, dated asks from the workspace's existing price lookup qualify. Missing evidence remains unknown. A unit ask does not establish available depth, a full purchase cost, or a merchant offer.

The player explicitly picks one replacement per known shortfall. Only confirmed items enter that screen's shopping list. On a vendor run the item must also have an observed usable vendor offer for the quantity; merchant pack sizes and costs remain subject to the existing routing logic. A confirmed alternative is only a temporary plan choice. It does not change targets, reserve stock, buy or consume anything. Exports that have no replacement picker do not choose a substitute on the player's behalf.

## Workspace ownership and backup

Save and remove use workspace-owned events on the workspace stream. The group book validates conflicts, and journal undo restores the prior version only if it still fits without overwriting later edits. Private workspace backups add an optional bounded section, with no schema version bump. Merge adds disjoint groups only; conflicting IDs, names, or members stay as they are in the destination, and the destination book is checked at append.

New demos show a fictional recovery group with pooled stock and a sample vendor offer; market asks remain unknown in demo.

Build, Arc proxy generation, specs, browser and live observations were not verified in this slice.
