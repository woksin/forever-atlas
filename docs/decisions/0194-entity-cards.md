# 0194. One entity card for items, characters, goals and timers

Status: accepted (B-392). Not built or run.

## Context
Item, character, goal and timer names appear on many screens, each answering different questions. "Where is it?" (B-332) already answers for items.

## Decision
- One frontend card (`Layout/Cards/EntityCard.tsx`) opened from a small info button after a name. It always shows the same four headings: where is it, what needs it, what is it worth, what is due.
- Items reuse `WhereIsItem` unchanged. Characters, goals and timers use one small read model `EntityCardOf` (`Workspaces/Search/Card`), computed from existing read models, workspace-scoped, storing nothing and adding no events.
- Unknown stays unknown: a missing fact is stated as not observed or not recorded. An item the catalog never observed shows `Item #id` and says only the id is known. Worth has no value for goals and timers; a character's worth is its last observed carried gold with age. Item worth is the latest single ask, with a pointer to Market for the range, because `WhereIsItem` carries one ask, not a range.
- "Open in" keeps shared filters (`workspace`, `character`, `market`) and adds `from` (current path and search). `CardBackLink` in the shell shows a Back button for same-app absolute `from` values only.
- Destination screens do not yet read `goal` or `timer` params to highlight a row; they are carried for later.

## Consequences
Wired on Inventory, Workshop planner, Market, Agenda, Goals and Today (goal signal and selected character). Cards are not yet on every name. Not built, specced or run.
