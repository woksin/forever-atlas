# ADR 0318: Keep alt roster plans separate from evidence

Status: Accepted, unverified (B-524).

## Decision

Characters lets the player record the intended professions, secondary skills and existing role types for each active alt in the selected workspace. Plans can name a skill before it is seen in an import. Skill names are matched using the profession matrix's keys and the secondary view's explicit aliases. There is no translation table, guessed skill-line mapping, or restriction based on a supposed Forever profession limit. Planned roles do not change a character's assigned roles.

The comparison uses the same rank, cap and source precedence as the profession matrix. A skill is marked missing only when a dated complete list omits it and there is no retained positive evidence for that skill. A partial list or an observed recipe without a rank does not establish the rank. A recorded rank of zero is shown explicitly. The plan summary lists alts with missing or unconfirmed coverage. Current roles are player-assigned tags, not inferred; when no role set has been recorded the comparison says so.

For an unconfirmed skill, show up to five other active alts with a positive rank or dated recipe evidence, prioritizing recipe evidence. A rank is not proof that the alt can craft a particular item. Where there is evidence for a concrete recipe, link to Workshop's existing **Who can craft it?** view for readiness and other details. The roster plan recommends no training, crafting, transfer, or role change in-game.

## History and backup

A plan belongs to its character stream. The command checks the workspace index and refuses retired or linked-away characters. An empty plan clears it. Recent Changes records saves and clears and can undo the latest available edit with a compensating event; both event types are registered for workspace erasure. Linking characters does not move a plan between them.

The optional `rosterPlans` workspace backup section carries nonempty authored plans, not evidence or advice. Restore uses the file's character identity map. Merge compares whole plans and adds only to characters without a plan; it never overwrites a differing plan or copies a linked-away character's plan to the kept character. The merge protects destination plan reads against concurrent edits.

## Verification

Fresh demo workspaces show synthetic examples of covered skills, a missing skill, an unknown skill and an alternate crafter. Existing workspaces are not seeded. Build, proxy drift, replay, backup round trips and browser behavior are unverified.
