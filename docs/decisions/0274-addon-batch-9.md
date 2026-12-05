# 0274 — Quest needs, gathering receipts and reward offers

Status: Accepted for source implementation; live Forever verification pending (B-007).

The addon reads only the player's own evidence out of combat. No protected operation or game action is called. Unsupported or ambiguous evidence stays unknown. The companion carries the versioned sections through the account export and portable workspace formats; workspace deletion removes them with their character streams. Linked characters do not manufacture evidence for their replacement.

## B-483: Quest-item needs

Debounce quest-log changes and defer combat updates to `PLAYER_REGEN_ENABLED`. Read objectives through the client's quest log without selecting a quest. A client objective must explicitly identify its item; never infer it from text, objective index or a quest database. Legacy text/finished readings do not imply numeric counts. A readable empty log can supersede older objectives; a failed or unbounded read cannot.

Sum the last observed requirements per item, including ready-to-hand-in objectives still on the log. Do not subtract the quest log's `have` and then subtract holdings again: the log can already be counting the same bag items. Show observed bag/bank stock and compute a shortfall only with complete, fresh holdings and known requirements. Known item needs claim stock before sell/vendor advice. Unknown quantity is not free stock; whole stacks are kept conservatively and only current, explicitly unbound bag/bank stacks cover the shared claim. This is a stock total, not a guarantee that every copy can be turned in on any character.
