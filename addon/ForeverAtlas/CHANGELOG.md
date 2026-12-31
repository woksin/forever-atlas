# Forever Atlas addon changelog

## Unreleased

- Norwegian text uses one word, *karakter*, for a character (B-671).

- 0.2.29 replaces the window's sixteen tabs with Now, Bags, Goals, Session and More (B-650). Now shows up to five lines from cached data; every other page is a row under More, and `/fatlas` opens Now, and the other commands and launchers open the same pages as before. The page names are translated to Norwegian. Forever client unverified.

- 0.2.28 adds **AddOns → Atlas** with account-wide observer, login, minimap launcher and tooltip settings in English and Norwegian Bokmål (B-548). Reset restores the defaults for the controls shown and leaves character overrides alone. Forever client unverified.

- Lets each character override the addon's login notices (including the Agenda panel's timers and resets), launcher, tooltips, helpers, window scale and diagnostics (B-593). Turning character settings off restores the account defaults without deleting the overrides. Live Forever behavior is unverified.

- Queues observer scans outside combat and loading screens (B-547), with a per-frame budget. Scans that time out or lose their open window leave the previous observation unchanged. `/fatlas stale` and `/fatlas cost` show deferred, dropped and run counts for the current session. Live Forever behavior is unverified.

- Records confirmed manual auction posts (B-562), including the chosen terms and, when available, the deposit and a cached competing ask. The addon does not post, cancel or search. Live Forever posting APIs are unverified.

- 0.2.27 records automatic play-session receipts at logout or UI reload (B-544). The close uses cached client readings; missing readings stay unknown. Live Forever behavior is unverified.

- 0.2.25 adds the client’s resting flag at logout and an initial-login marker to the optional played-time snapshots for the companion’s Rested XP bank (B-543). The Forever APIs and lifecycle are unverified.

- 0.2.22 records bounded item set progress, member names and bonus lines seen on equipped or carried items (B-538). Collection uses a hidden tooltip outside combat; tooltip layout and API behavior on Forever are unverified.

- 0.2.21 displays one optional, build-matched encounter prep excerpt in the compact Agenda panel (B-537). It is never sent in game. Live Forever behavior is unverified.

- 0.2.19 reads binding and displayed group-loot trade windows from available bag-slot tooltips (B-533). Unreadable values stay unknown; Forever support is unverified. The addon never trades, mails or lists items.

- 0.2.16 adds a read-only realm clock observation for the companion’s time converter (B-542). The optional section pairs `GetGameTime()` with `GetServerTime()` without a local-clock fallback. Live Forever support is unverified.

- 0.2.14 observes visible weapon, defense and other non-profession skill ranks and their age without expanding the skill list or training anything (B-509). The Forever skill API and heading conventions are unverified.

- 0.2.13 adds `/fatlas panel`, a compact Agenda and Shopping view of cached exports with current bag counts when available (B-523). The panel opens only on request and closes for combat. Live Forever behavior is unverified.

- 0.2.12 adds `/fatlas help` (also `/atlas help` when unclaimed), typo suggestions and the same localized command list in Settings, with cached-export requirements (B-522). Live Forever behavior is unverified.

- 0.2.10 records recipe difficulty colors, skill and time from the character's own open profession window (B-508). This read-only observation uses an optional SavedVariables section; the Forever APIs are unverified.

- 0.2.8 extends merchant sightings with bounded, coin-only purchase offers and optional map coordinates near the player when the merchant opens (B-503). Existing recipe sightings remain separate. Vendor runs reuse the current Route cache and explicit TomTom action. Live Forever behavior is unverified.

- 0.2.7 adds an optional item tooltip line for the last exported market ask, source and scan depth (B-497). Old asks are marked stale. A scoped Connector cache is required; live Forever behavior is unverified.

- 0.2.6 shows manual auction posting-rule hints when a Sell export proposes a rule-based price, stack size and duration (B-494). Exports without these rows still use schema 2. Older addons ignore schema 3 sell files; update the addon and Connector. Live Forever behavior is unverified.

- 0.2.5 records daily and weekly quest observations in a private SavedVariables section. Use `/fatlas repeatable` to set or remove unverified cadence, reward and completion-flag assumptions. Live Forever support is unverified (B-493).

- 0.2.4 adds a read-only **Craft Queue** tab for a saved Workshop plan exported through the Connector (B-500). It estimates progress from new output seen in bags; it never crafts or writes progress back to the app. Live Forever behavior is unverified.

- 0.2.3 adds read-only **Needed for** item tooltip lines for cached goals, production reagents, keep rules and restock targets, plus recent quest objectives that report an exact item ID (B-369). Missing caches or tooltip hooks stay silent. Forever hook and quest-item support are unverified; update the Connector to use Goals schema 2.

- Added optional version 1 active-buff snapshots outside combat and a private gain log on supported Classic clients (B-488, B-490). Forever API and flavor support are unverified.

- Added optional, read-only PvP rank, honor, rank point and weekly progress observations (B-424). Values are captured only when the client reports them. Forever API and event behavior remain unverified (B-007).

- Added the optional `deaths` section for the player’s observed deaths (B-415). No combat data is read; a missing cause stays unknown and live Forever support is unverified.

- Added the optional `xpGains` section for observed XP changes and timed stretches. Cause and rested XP are recorded only when supported by the client report; live Forever behavior is unverified.
- Added passive bind/hearthstone and opened flight-map readings for companion travel planning (B-410–411), plus gold in/out grouped by the open vendor, mailbox, trade, auction or turn-in window in farm sessions (B-412). All are optional and unverified on Forever. No items, travel or transactions are initiated.
- Export the latest guarded total quote at a repairer the player opens (B-408); equipment durability keeps its own observation time. Include optional client-reported per-item vendor prices in bag and bank stack snapshots (B-409), with missing prices left unknown. Both are unverified client data. These observers do not open or interact with merchants, repair, or sell.

- Agenda v2 adds a dismissible, opt-in login panel (B-351) and the next five cached due dates across alts in the minimap and Data Broker tooltips (B-352). The panel replaces the Agenda chat count and shows this character’s due timers, expiring mail, checklist and cache age. Both locales are supported; schema 1 caches remain readable without cross-alt or checklist data. Live Forever and broker display behavior are unverified.

- Added **Where is it?** to Atlas hub (B-353). Search the current alt holdings cache by item ID or locally observed name for bags, bank, mail and auction counts with observation ages. Known alt inventory addons take precedence. Live Forever behavior is unverified.

- Added the read-only **Forever Atlas** LibDataBroker feed (B-339) for cached Agenda counts or Today suggestions, with cache age, a short tooltip and a click to open the addon. It is available only when another addon provides LibStub and LibDataBroker-1.1. Live Forever and broker display behavior is unverified.

- Added `/atlas stale` (also `/fatlas stale`) to show missing or more-than-seven-day-old observations for this character, with manual refresh guidance. The command only prints text; `/atlas` is registered only if free. Live Forever behavior is unverified.

- Record bag and bank capacity, free slots, and equipped bag types where the client reports them. Bank capacity is captured only while the bank is open. The version 2 sections keep existing occupied-slot stack counts without adding another slot list. Live Forever behavior is unverified.

- Added opt-in read-only inbox totals, COD and expiry warnings, grey-item advice with Sell v2 and Never sell protections, a repair estimate with a warning threshold, and base item level in tooltips. Loaded overlapping addons take precedence. The player performs all transactions in Blizzard's UI. Live Forever behavior is unverified.

- Added a read-only Goals tab and Hub cache status for open account goals owned by the current character or shared across the workspace. Shows exported progress, deadlines, owners and plain-text next steps; nothing is updated or performed in game. Live Forever behavior is unverified.
- Added a character-matched Targets cache with hub status and optional item tooltip lines for restock quantities, live bags when available, and open drop attempts as exported. A drop chance is shown only as the player's estimate. Live Forever behavior is unverified.
- Added an opt-in mailbox helper and Hub cache status for exported alt mail plans. It shows the recipient, planned quantity, binding state and available live bag counts, and supports bag-slot highlighting and a copyable recipient on ready rows. Mail entry, attachments and sending are manual. Live Forever behavior is unverified.
- Added an opt-in auction-house Post helper for matched, unexpired Sell v2 caches. It shows live bag-slot quantities, cached unit prices, cache age, reason codes and Keep flags. Slot highlighting and optional copyable unit prices leave posting entirely manual. Live Forever and Auctionator layouts are unverified.
- Added the optional `playedTime` section: level and experience snapshots at login, logout and level-up (at most 200), plus total and this-level played time whenever the client reports it, for example after `/played`. An opt-in setting, off by default, requests it once per login; the chat lines are left as the client prints them. Live Forever behavior is unverified.
- Added an opt-in merchant Sell helper that matches Vendor and Keep advice to live bag slots, shows cached unit values for Vendor advice, and highlights slots without selling. Live Forever behavior is unverified.
- Added Atlas hub with cache status, age and expiry for Agenda, Shopping, Raid prep, Sell and Route, and the last local export time. The draggable minimap launcher opens Atlas hub or Settings and uses optional runtime broker libraries when available.
- Added configurable item tooltip lines for raid prep shortages, shopping needs and cached Sell advice, with cache age and more lines when hovering with Shift. Sell schema 2 adds Keep decisions with reasons and Post/Vendor reason codes. Live Forever behavior is unverified.
- Added a Route tab for cached Farming waypoints. With TomTom loaded, add pins explicitly and clear only the temporary pins created by Atlas in the current UI session. No pins are added automatically. Live Forever behavior is unverified.

- Record observed dungeon and raid entries in a versioned SavedVariables section. This is not the game’s instance cap counter.

- Added a Raid prep tab for cached character assignments, with live remaining item counts where supported and read-only manual check states. An optional login reminder for upcoming linked raids is off by default. Live Forever behavior is unverified.

- Added the Shopping tab for cached Workshop lists, with remaining quantities adjusted for net gains in the current character's bags and a manual-shopping highlight when the auction house is open. No auction queries or purchases are made.
- Added the Agenda tab for a separate, character-matched cached export of upcoming dates, with client-local times, generation time and recorded provenance. Added an optional login count for the next 24 hours (off by default).
- Added **Settings → Data** with approximate observation counts, confirmed 7-, 30- or 90-day pruning, and per-section local clearing. Import IDs, generated caches and active farm sessions are preserved. An oversized inherited item catalog now returns to the existing 512-row cap on its next write. Live Forever behavior is unverified.
- Expanded the optional `talents` section to include observed Classic talent tabs, ranks, points spent per tab and unspent points where the client exposes them. No loadout or build is inferred; live Forever behavior is unverified.

- Equipment snapshots now include confirmed empty slots and optional per-slot durability, raw enchant ID and item level when supported by the client. Equipment changes, durability updates and closing a merchant refresh the snapshot through the throttled observer queue. No repair costs or enchant rules are inferred; not verified in the live Forever client.
- Added optional per-mail expiry evidence to the `mail` section: for each inbox mail with attachments or attached money (at most 100), the expiry derived from the remaining days at observation, attached money in copper and whether it is cash on delivery, with its amount. The sender, subject and body are not read. Omitted when the client does not expose it; importers without support ignore the new field.
- Added the current character's completed quest IDs to the `quests` section where the client exposes completion history, capped at 20,000 IDs. The section stays partial.
- Added the `questHistory` capability flag. The quest collection setting covers the quest log and completion history.
- Added the `auctionMail` section: auction house invoices (sales, purchases and pending sale notices) read while the mailbox is open, kept as a log of at most 100 records for the current character. Each record has an identifier built from the invoice kind, item name, amounts and mail expiry; the other player's name, the sender, subject, body and mail gold are not read into the export. Expired and cancelled auction mail is not recorded.
- Added visible reputation rows with client names, standing IDs, raw bar values and header flags. Rows can be exported without a faction ID; existing in-standing progress stays compatible.
- Added an optional client build section per observed character, including build details, realm and a raw Hardcore flag where the client exposes them. This does not infer the realm ruleset.
- Added the `auctionInvoices` capability flag. The mailbox collection setting covers attachments and auction invoices.

## 0.2.0

- Added the draggable command center, character and inventory views, professions, timers, manual farm journal, shopping guide and settings.
- Added opt-out observation categories and feature-detected own mailbox, currencies, recipe and cooldown, reputation, quest, talent, lockout and auction observations. Preserved the core SavedVariables v1 import contract.
- Added independently configurable item tooltip lines, deferring overlaps to compatible loaded inventory and auction addons.
- Added scoped, expiring, offline companion data with an empty packaged fallback. Added release metadata; client compatibility and publication are pending.

## 0.1.0

- Added observation of character identity, bags, bank, equipment, professions, and money where supported by the client.
- Added `/fatlas status` and `/fatlas export` for the schema v1 SavedVariables handoff.
