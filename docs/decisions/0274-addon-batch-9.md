# 0274 — Quest needs, gathering receipts and reward offers

Status: Accepted for source implementation; live Forever verification pending (B-007).

The addon reads only the player's own evidence out of combat. No protected operation or game action is called. Unsupported or ambiguous evidence stays unknown. The companion carries the versioned sections through the account export and portable workspace formats; workspace deletion removes them with their character streams. Linked characters do not manufacture evidence for their replacement.

## B-483: Quest-item needs

Debounce quest-log changes and defer combat updates to `PLAYER_REGEN_ENABLED`. Read objectives without selecting a quest or expanding headers. A collapsed or unreadable header, or a non-header count that does not match the client's `numQuests`, leaves the prior capture unchanged. Only a readable empty log can clear older objectives.

A client objective must explicitly identify its item; never infer it from text, objective index or a quest database. Legacy text/finished readings do not imply numeric counts. Confirming `row.itemID` or another reliable client item reference on Forever remains an open probe. The `GetItemInfo` cache cannot establish that a localized objective name refers to a particular item ID, so it is not a fallback. An unidentified item never drives a stock claim.

Sum the last observed requirements per item, including ready-to-hand-in objectives still on the log. Do not subtract the quest log's `have` and then subtract holdings again: the log can already be counting the same bag items. Show observed bag/bank stock and compute a shortfall only with complete, fresh holdings and known requirements. Known item needs claim stock before sell/vendor advice for 14 days after capture; after that the objectives remain visible but stop claiming stock. Unknown quantity is not free stock; whole stacks are kept conservatively and only current, explicitly unbound bag/bank stacks cover the shared claim. This is a stock total, not a guarantee that every copy can be turned in on any character.

## B-484: Own gathering nodes

Require a supported own gather success and a nearby loot opening with one matching GameObject (herbalism/mining) or Creature (skinning) source, followed by matching self loot receipts. Offers are not yields. Node name is optional: the source must match the GUID of an already visible unit to use that unit's name; object sources may not expose a name. Map API failure leaves the spot unknown. World positions use 0.5% map cells; no source GUIDs or chat text are retained. Combat invalidates incomplete correlation instead of reconstructing a transient loot window from a new context after combat. A closed window with already confirmed receipts can be saved on `PLAYER_REGEN_ENABLED`.

The bounded history drives per-zone counts of retained receipts by cell and confirmed yields, not spawn density or live availability. A receipt is linked to a farming session only when it overlaps a unique session for the same character; no yields are copied into or revalued on the session. No routing, waypoints or targeting.

## B-485: Quest reward choice values

Record `QUEST_COMPLETE` choices in the visible reward context for the player, with the client quest ID/title, item link ID, choice quantity and cached item sell price and binding when readable. Defer in combat and use the reward context only if still open afterward. Cache refreshes are limited to the same open offer. The observer never selects, accepts or completes a quest. Display the latest observed offer per quest and alt beside the leveling queue, not a list of live or unclaimed rewards.

Show the client's vendor total, a non-fixture workspace-market reference for explicitly tradable choices, and the priced material yield of the alt's most recent own B-472 receipt for the same item when all materials have references. A sample is not an expected disenchant result; neither it nor a gross auction reference guarantees proceeds. Show the offer age, the auction price age, and both receipt and oldest material price ages for the sample. Missing or unsupported evidence stays unknown. These are alternatives, not additive values.

Forever live API probes remain open: quest-log entry/objective shape, item ID and counts; gather spell/event ordering, loot GUID/slot shape, self-loot templates, map and node-name availability; reward quest context, cached item binding/sell price and event ordering.
