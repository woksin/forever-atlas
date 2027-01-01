# Feature tour

What Forever Atlas does, grouped by what you want to get done. Pages open from the left navigation, which has fifteen rows. Some pages sit under a row and open from the links at the top of its page: Raid prep under Groups, Guide under Goals, Coach under Ledger, Professions and Craft for a player under Crafting, and the data-quality inbox under Settings. Alert history opens from a link at the bottom of Today. The command palette (Ctrl/Cmd+K) searches pages and characters and, from two typed characters, items, recipes, gold goals, quests, reputation factions, content facts and watchlist items in the selected workspace. It also finds the views inside a page, such as *Restock* in Inventory, and understands common other words, such as *gdkp* for Group splits.

Some panels show one short sentence about their figures and keep the longer explanation under **About these numbers** or a similar line. Printed pages include it.

CI builds the app and runs its specs on every change. **Nothing has been verified in a live Forever client**, and bundled catalog, market and quest data is invented sample data. See [limitations](limitations.md).

## Plan your evening

**Today** (`/today`) is a ranked plan of what to do with your time. You set goals, available time and a cash reserve, mark activities eligible or not, and regenerate when you want. Each recommendation shows its evidence, and you can bookmark, dismiss, snooze or mark it done. What to do, why, what could go wrong, what to check first and what the advice assumes are written in the language you chose. So are the notes about default settings, the score names in the evidence and the risk notes on the built-in farming routes. Past plans have permalinks. The session plan starts with its first four steps and the ranked list with its first three actions, and a button shows the rest of each; the filters always search the whole list. The login order shows the first character, and a button shows the others. **What this plan is based on** opens the market, reset time and catalog version; a warning about old or missing data is always visible. Your gold per hour by activity, the suggestions that are not shown, your goals and the downloads sit in closed sections below it. Ranking is deterministic arithmetic, not a prediction. You can export Today as cached advice for the addon. The companion window link and the HTML snapshot export are at the bottom of the page.

![Agenda: upcoming items across characters](../screenshots/agenda.png)

**Agenda** (`/agenda`) has seven sections. **Up next** (`/agenda`) holds the list, adding timers and reminders, and the addon export. **Seven days** (`/agenda/week`) holds the week and the calendar export. **Lockouts and resets** (`/agenda/lockouts`), **Events and groups** (`/agenda/events`) and **Repeatable quests** (`/agenda/repeatables`) hold the rest. **Be ready on time** (`/agenda/be-ready`) counts back from a start time through the steps you type, says when to log in, and has a message to copy; it saves nothing. **One more run?** (`/agenda/one-more-run`) takes how long your last runs took and when you have to stop, and says whether another run fits; it saves nothing. Together the other sections cover deadlines and timers: profession cooldowns, lockouts, instance entries (with an hourly-cap estimate that is **unverified**), world buffs as observed (never counted down or predicted), gold goal deadlines, and raid plans. Opt-in browser notifications cover Agenda, Market and undercut categories while a tab is open. Reset times are never guessed.

## Know your characters and gear

![Characters: the roster](../screenshots/characters.png)

**Characters** (`/characters`) is a roster with completeness per section, with links to the journal and the comparison above it. Each character has a hub with recommendations, holdings, professions and cooldowns, quests, lockouts, instance entries, mail expiry, cash flows, an equipment audit (durability, empty slots, missing enchants where the addon observed an enchant ID of zero), observed gear-upgrade deltas, gear sets from ItemRack or Outfitter, and an AutoBiographer journey timeline with a five round game, Guess the date. Sections say "No data imported" or "Stale" (older than 7 days).

![Inventory: holdings across demo characters](../screenshots/inventory.png)

**Inventory** (`/inventory`) has four sections. **Items** holds one holdings table with a location filter, plus Explore, totals and currencies. **Move** holds mail routing, the transfer checklist, sell-down and the link to Storage. **Restock** holds restock targets and the vendor run. **Sources** holds observation state, unnamed items and the guild bank. It shows holdings per character and location (bags, bank, equipped, mail) with known, stale and unknown states and account totals marked as lower bounds when something is unknown. You can set a reserve per item, restock targets, and mail routing rules (which character should receive which items). Binding is shown only when the addon reported it; absent means unknown. A per-workspace policy decides whether non-bag stock such as a fresh mailbox counts as available. It is in **What counts as available stock** below the table, closed by default; the title says when custom rules are in use. **Storage and bag space** under Move opens **Storage** (`/inventory/storage`), with observed bag space, vendor candidates and stacks you could combine.

**Guild bank** (Inventory, **Sources**) shows the tabs your characters have viewed and what changed between readings. A reading does not say who made a change.

![Guild bank: one invented tab and the changes between two readings](../screenshots/guild-bank.png)

**Collections and Guide** (`/guide`, `/goals`): Collection goals (mounts, pets, appearances, achievements, exploration) with manual acquisition and a shared-run planner within a time budget. Observed mount journal entries from the addon are shown but not mapped to goals. The demo collectible catalog is demo only.

## Level up

![Progression](../screenshots/progression.png)

**Progression** (`/progression`) has two sections: **All characters** compares the whole roster, and **This character** follows the character you pick. It has gear stat weights, upgrade goals, an observed-upgrade advisor and a gear history that shows what changed between complete equipment readings, Pawn tag exchange, quests and attunements, reputation goals, a leveling route with a time-played and pace panel, and training needs. The gear page explains upgrade comparisons, how to get an item, and what evidence is missing in English or Norwegian Bokmål. Names from the game catalog stay as recorded. Score columns appear once you have chosen stat weights, and entering your own weights is folded away until you need it.

- **Level splits** (Progression, leveling, **Splits**): time per level for a character, compared with your best from retained observations, with a sum of best and possible saving. Italic times are estimates. Levels before you installed the addon are unknown.
- **Race a friend**: use **Export my splits** to preview and save a file for one character under a nickname you choose. Import up to three friends to compare times without changing your bests. Imported splits stay in this browser and can be removed from the table.

![Level splits: two characters next to an imported friend](../screenshots/level-splits.png)

- **Live splits in game**: on level-up the addon prints the time the level took, once it has a played-time reading from this session. To compare against your best, generate the level-splits cache with the Connector (`write-level-splits`, see the [Connector guide](../integrations/connector.md#in-game-level-splits)). You can turn the line off in the addon settings.
- **Dungeon splits** (Progression, **Instance runs**, **Splits**): your retained runs of each dungeon across characters, with the best and median clear time, the time between bosses and the difference from the best run. A run without a recorded exit is shown as incomplete. Clear time is time spent inside, not proof that the dungeon was completed.

![Dungeon splits: invented runs of two dungeons compared with the best one](../screenshots/dungeon-splits.png)

## Make and keep gold

![Market](../screenshots/market.png)

**Market** (`/market`) has five tabs, each with a second row for its pages. **Prices** holds the screener, the price index and the appraisal. **Sell** holds Sell or keep, My auctions, the listing review and trade chat. **Buy** holds deals, wanted items, watchlist alerts and opportunities. **My trades** is the portfolio. **Sources and more** holds the sources, the scan coach and Higher or lower. Choosing a tab opens its first page, or the one you last had open there; the browser's Back button returns to the previous page. Existing links still open the same place.

![Sell or keep: one row per stack with the advice, the price and its age](../screenshots/sell.png)

- Screener with watchlist, materials, consumables, gear and recipes views, freshness and confidence chips, and a Sources page with provider health, where each source is a closed section that shows its state. Depth near ask, spread, 7 day change and volatility are hidden until you turn them on under Table preferences; a column choice you have already saved is kept.
- Item pages (`/market/items/:id`) open with the item's name and price, then price history, provider coverage, watch toggle and alert thresholds. Minimum asks are asks, not sales.
- Buy timing on the item page: which weekday and hour had the lowest asks in the last eight weeks of price history. Hours without a scan stay blank.
- Portfolio with manual trades, weighted-average cost and trading profit and loss from counted auction sales.
- My auctions: your listings compared with fresh asks, with relist suggestions.
- Sell or keep: advice per stack that respects saved plans, raid prep, reserves and a keep-list. Estimates show their evidence, and unknown proceeds stay separate. Each row shows the advice, the price and how old that price is; sources, fees and vendor prices are under **Evidence**. The reasons for selling or keeping a stack, and the best-use explanations on item pages, follow the app’s language.
- **Deals**: below-vendor, below-typical and craft-spread opportunities, with watch and exclude actions. Vendor prices for your own stacks and your buy rules are closed sections with a count. Flip candidates are not offered because no source retains per-listing depth. The deposit is not subtracted from the gap.
- Price index (`/market/index`): fixed baskets of up to 20 weighted items using daily median asks.
- Higher or lower (`/market/higher-or-lower`): a ten round game on prices from your own imported Auctionator, AHDB or Auctioneer scans. Guess which of two items had the higher asking price. Only items with a name and a price from the last seven days count: example data, older prices and prices dated by the file time alone are left out. It needs at least 20 such items. Your best streak stays in this browser. These are prices seen at your last scan, not advice about buying or selling.
- What-if exit calculator on the item page, folded until you open it. It does not model depth or sale likelihood.
- Alert history (`/alerts`) of Agenda, Market and undercut browser alerts, with acknowledge and snooze.

Price sources: local addon price snapshots and your own imports. The built-in offline provider has 57 **invented** items and is labelled fixture. A third-party provider adapter exists but is disabled by default and has never been called. No verified live market source exists yet.

**Gold Coach** (`/economy/coach`): your recorded net for a period, income and spending mix, gold per hour from your sessions (at least three rated sessions), possible leaks such as fees and repairs, and up to three plays for the week. It describes past records, not future returns.

**Ledger and gold goals** (`/ledger`): The ledger composes realized cash flows (imported sales, manual entries, optional Journalator legacy import) with per-character gold history. **Gold goals** take a target, optional deadline and pace window; progress uses the gold last observed, a missing character makes the sum a lower bound, and the projected date is arithmetic, not a forecast. Recap (`/recap`) is a read-only weekly summary with Markdown export.

## Craft and gather

![Workshop](../screenshots/workshop.png)

**Crafting and Professions** (`/workshop`, `/professions`): professions shows observed skills and recipes (secondary and class professions included, unverified) and cooldown timers. Workshop compares crafting against buying, computes shopping lists, and finds the cheapest skill-up path. Production plans are advice; you can save a plan snapshot. Workshop's explanations, blockers and assumptions follow the language you chose, also in plans you saved earlier, and so do the notes under a skill path and on secondary and class skills. Shopping lists export as text, CSV or an Auctionator import string whose format is assumed, not verified for Forever. Recipes come from observed data first; the catalog is fixture-based and labelled. **Craft for a player** (`/workshop/craft-for-a-player`) adds up the materials you bring, your time and an optional extra, says what to ask and what an offer leaves you, and has a message to copy; it looks up no prices and saves nothing.

**Farming** (`/farming`): a manual session journal (start, pause, resume, end, loot, costs, sales, notes) with realized and provisional value kept apart and gold per active hour. Route ranking blends a catalog benchmark with your measured sessions and shows confidence. Also: a personal loot log (`/farming/loot-log`), drop attempt tracking (`/farming/drop-attempts`; with your own drop-rate estimate you also see the "chance by now", a hundred imagined hunters with your luck, and how many attempts give an even or nine-in-ten chance), a TomTom waypoint export from imported GatherMate2 nodes, and **Farm or buy** (`/farming/farm-or-buy`), which compares farming an item with earning the gold to buy it and gives the price where they cost the same. It works without imports and saves nothing.

![Drop attempts: a hundred hunters with 100 attempts each, 63 of whom would have seen the item](../screenshots/hundred-hunters.png)

## Run a group

Choose **Groups** in the left navigation. It opens **Next raid** (`/groups`), which says in four short lines whether a raid night is chosen, what the supply drive still needs, how many members have a current loot profile and how many splits are not closed. The links at the top of the page lead to the other group pages, with Raid prep first. The overview needs a real workspace.

Start by typing labels for the people you play with in **Group members** (`/groups/members`). The [group loot guide](group-loot.md) walks through the whole flow with an example.

| Page | What you get |
| --- | --- |
| **Group splits** (`/groups/splits`) | Who was there, what went in the pot, costs, confirmed sales, a banker cut, a copyable statement and a payout checklist; can start from a finished run with the items you tick |
| **Supply drive** (`/groups/supply-drive`) | One list of what the group needs before a raid, with promises and hand-ins, what your own characters hold in bags and bank, and a copyable list of what is still missing |
| **Loot rules** (`/groups/loot-rules`) | Versioned rules (loot council, MS+1, soft reserve or priority list), who agreed, copyable terms, and a decision log |
| **Loot council** (`/groups/council`) | Members' self-reported profiles side by side for one item, ordered by your agreed criteria. Paste several drops to work through them in turn. **Who wants what tonight** lists the items members' profiles ask for and opens one on the board. No overall score; the council decides |
| **Share loot profile** (on Progression) | A member picks what to include about one character, previews the file and sends it themselves |
| **Award history import** (on Loot rules) | Bring past awards from your own Gargul or RCLootCouncil file, after a preview |
| **Copy awards** (on Loot rules) | A text of who got what in one raid, to paste in your group's chat. Names can be left out |
| **Trade windows** (on Group splits and Loot rules) | A rough estimate of how long a matching bag item is still tradable, from your last bag read. Check in game |
| **Fair draw** (`/groups/fair-draw`) | An order for a list of names that everyone can check: the same names and the same word always give the same result |
| **Keep or pass** (`/groups/keep-or-pass`) | You won an item someone else wants too: how long another one could take, from your own estimates, and a message to copy for either answer |
| **Rehearse loot rules** (`/groups/loot-rehearsal`) | The group has not agreed on a rule: 100 made-up seasons played under five rules, to compare who gets their top item and how long anyone waits |
| **Tonight's dungeon** (`/groups/tonights-dungeon`) | Everyone wants a different dungeon: the runs that help most of you in the time you have, who gets nothing, and a message to copy |
| **Who does what** (`/groups/raid-jobs`) | Type the raid jobs and who can do them. See how to share the jobs, which places still need a player, and a message to copy |
| **Fair bench** (`/groups/fair-bench`) | More players than places: who sits out tonight, so that turns even out and you keep the tanks and healers you need. Copy a message, and a list for next time |
| **Settle up** (`/groups/settle-up`) | Several of you paid for things the group shares: who sends how much gold to whom, in a few payments, and a message to copy |
| **Bingo** (`/groups/bingo`) | A raid night game: type the same word as your friends and your own name, and tap your card when something happens. It stays in your browser |

## Prepare for raids and wrap them up

**Raid prep** (`/raid-prep`): raid plans, assigned checklists, restock needs, readiness and `.ics` calendar snapshots. The **readiness card** lets you copy a short summary of one character's readiness to share. Progression also shows a **raid night wrap** and cost per night: priced consumable uses, recorded repairs and GDKP payments against priced loot and coin. Unknown amounts stay unknown, so neither side is a complete total. The built-in catalog is a synthetic fixture and does not describe the real game.

## Look back

![Recap of the last seven days](../screenshots/recap.png)

**Recap** (`/recap`) includes a weekly summary with Markdown export. A section with entries shows its title and total; open it for the entries and their source.

**Saga** groups a character's records into monthly chapters. **Atlas Wrapped** at the top turns a finished month or year into cards you can share one by one. Cards show counts and levels, never gold.

![Atlas Wrapped: one month of an invented character as cards](../screenshots/saga.png)

Under **Time capsules**, write a private note to your future self. Choose either a future date (in the time zone where you seal it) or a character and a level they have not reached. While it is sealed, Recap shows only the target. The note opens on the date or after an import observes the level, even if the character is archived. If you link the character to another roster entry, the capsule follows the character you keep. If you undo the link, a note you have already read can be sealed again until the level is seen on that entry. **Today** shows **A capsule opened** for seven days after the opening date or a dated played-time snapshot that shows the target level. A roster level without a dated snapshot opens the note in Recap but does not show the Today card. If a full backup restore cannot match the character, the note is readable and Recap explains why. A selective merge leaves out capsules for characters that are absent and not being imported. Merging the same file again does not bring them back, so import those characters first or merge from a new export. You can discard an open or sealed capsule; this removes it from the list and future backups, but not from local event history or earlier backups. Workspace erasure clears the local history. Capsules are included in private workspace backups, not copied or shared recaps.

![Time capsules: one opened note and two sealed ones](../screenshots/time-capsules.png)

**Alerts** (`/alerts`) keeps the history of Agenda, Market and undercut browser alerts.

## Follow announcements

**Content** (`/content`): Announcements, release dates and facts with propose, verify and reject states and an audit trail, an impact view, and forecasts with q10/q50/q90 bands and walk-forward backtests on retained Market asks. Forecasts show their source and withhold a result when history is short. `/content/review` holds your own knowledge corrections with evidence and accept or reject.

## Optional AI (`/advisor`)

Optional and off by default. Details and consent rules are in [Privacy](privacy.md).

- **Advisor chat:** configure one provider per workspace, pick data categories, review an exact preview of what will be sent, confirm, and get an AI interpretation shown separately from deterministic evidence. Prompts and answers are not stored.
- **MCP endpoint:** a read-only local endpoint for a trusted MCP client, enabled only by environment variables you set (workspace ID, token, expiry). Setup: [MCP guide](../integrations/mcp.md).
- **Assistant proposals:** separately opt in so a client may propose one Agenda reminder or manual collection goal. Nothing applies until you approve the exact preview; proposals expire after 24 hours.

## Settings (`/settings`)

Each setting is a closed section under a heading: Getting started, Imports, Your data, Appearance and alerts, Addons, versions and help, and Connections. Open one by its title, or type in **Find a setting**; a search result or a link from another page opens the section it points to.

| Area | Purpose |
| --- | --- |
| Demo workspace, imports | Load demo data; import SavedVariables and third-party addon files with a preview first; source history; unknown character mappings |
| Setup, Coverage (`/settings/coverage`) | A checklist and a characters-by-sections coverage matrix |
| Display (`/settings#display`) | English, Norsk bokmål or System to follow your browser. Some text is still English. |
| Theme (`/settings#theme`, inside Display) | Choose the app’s appearance. |
| Accessibility (`/settings/accessibility`) | Reduced motion, contrast, text scale 100-200%, time format |
| Browser notifications | Per browser and workspace, opt-in |
| Players met | Off by default; separate workspace opt-in with 30-day history and deletion controls. Details in [Privacy](privacy.md#players-met) |
| Diagnostics (`/settings/diagnostics`) | Health checks and a redacted support bundle you can read before saving; nothing is uploaded |
| Backups | Instructions for the Connector WTF backup (see below); local workspace restore points are under Settings → Storage |
| Workspace | Download a portable snapshot; import a snapshot into a new workspace after a preview, or merge it into the open workspace with a choice per section (nothing is removed) (restores only the sections it supports; see [limitations](limitations.md#backup-and-restore)); confirmed workspace removal |

### Backups

Two separate things:

- **Addon settings backup (Connector):** `ForeverAtlas.Connector backup | verify <id> | restore <id> --confirm --game-closed`. It copies allowlisted SavedVariables (and optionally `config-cache.wtf` and `AddOns.txt`) from one configured install and account into SHA-256 verified snapshots with retention (default 5). Close the game first. Restore makes a safety copy before replacing anything. Limits: 1,024 files, 32 MiB per file, 128 MiB total. Backups are unencrypted and may include character names. Cross-platform confinement and recovery from a partial restore are unexercised. See the [Connector guide](../integrations/connector.md#back-up-and-restore-addon-settings).
- **App data backup:** stop the stack and run `node scripts/local.mjs backup <archive>`; restore into a fresh project. See [backup and restore](../operations/backup-restore.md). The in-app portable snapshot is **not** a full backup (see [limitations](limitations.md)).

### Data and storage cleanup

- **Addon:** in game, **Settings → Data** shows approximate record counts per section, prunes observations older than 7, 30 or 90 days, or clears one section. See the [addon guide](addon.md).
- **App:** removing a workspace deletes workspace-scoped read models through a tombstone event. It does not erase Chronicle's event history; to remove everything, delete the stack's data volume (see [Privacy](privacy.md)).
