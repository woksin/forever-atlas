# ADR 0337: Plan a dungeon run from the player's own alts

Status: Accepted, unverified (B-541).

Agenda links to `/agenda/dungeon-party`. As in character comparison (ADR 0325), repeated `character` URL parameters hold the ordered selection in a workspace. The dungeon name and entered level bounds also live in the URL. The Arc query accepts two to five distinct, active character IDs in that workspace; retired or linked-away IDs are not selectable. Same-mode linked observations may supply evidence for a kept identity. Observed name suggestions use the selected alts' entry, lockout and recap evidence, not a dungeon catalog. The level fit only compares the last known level with the player's inclusive bounds.

One live read composes existing roster, instance, Agenda timer, equipment, storage and quest models. The dungeon name matches lockout names without case or outer whitespace; distinct difficulties stay visible. A partial lockout can contain older retained rows, so it does not assert a current save. A passed reset is not proof of a free lockout. The hourly budget reuses B-314's per-account and per-source counts and the player's hourly setting (or B-314's unverified default), and does not add overlapping logs. An undated log or one older than an hour does not produce a budget. It is an hourly estimate, not a daily-cap check or a guarantee of entry.

Repair uses the latest available repairer quote or observed equipment durability. Bag space counts ordinary free slots only and warns at five or fewer. Cooldowns keep Agenda's recorded, inferred and unknown distinctions. Quest overlap requires the same open quest ID on two selected alts in the same recorded region/ruleset and demo/real mode. Imported objective text is shown with its own age, not used to infer a dungeon association or the player's quest stage. Copy as text includes the shown evidence and is marked private.

The Agenda handoff only prefills an editable title on the existing manual **Other** week block. It does not place the block until the player saves in Agenda; no owner or source link is assigned automatically. The existing week-block title limit applies. Only that block persists under the existing week-block rules, not the roster selection or evidence. No new events, backup formats, addon data, invites, grouping or game input.

This uses whatever evidence the selected workspace already has, including labeled demo data; it adds no fixtures. Build, generated proxy/Arc binding, browser navigation, clipboard and week-block save behavior remain unverified.
