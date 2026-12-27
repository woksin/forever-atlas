# Addon guide

Forever Atlas is a free, open-source (MIT) addon. It records snapshots and a farm journal into your SavedVariables and shows cached advice produced by the companion app. Optional mailbox and merchant helpers provide advice only; you perform each transaction yourself. The addon does not send mail, trade with players, run an external network call, read private chat, store mail text or sender names, or ask for credentials.

**Unverified:** the addon and its candidate TOC interface number `16001` have not been tested in a live Forever client. Check your client's number with `/dump select(4, GetBuildInfo())` if supported. Restart the client after a new install or any TOC file-list change.

## Install

Extract `ForeverAtlas/` into `Interface/AddOns` so that `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc` exists. For a development copy, include the empty `Generated/*.lua` files (Recommendations, Agenda, Shopping, RaidPrep, Sell, Route, Targets, Mail). Do not point a live install at a release checkout. Steps for the app side are in [Getting started](getting-started.md).

## Slash commands

| Command | Action |
| --- | --- |
| `/fatlas` | Open Now. Drag the title bar to move the window |
| `/fatlas status` | Schema, generation, collection coverage and age for the current character |
| `/fatlas session` | Start, pause, resume or end a manual farm session; add costs and notes |
| `/fatlas export` | Prepare an export and show instructions; does not reload or sync |

## Panels

The window has five tabs. **Now** shows at most five lines: the next due time, mail that expires, the next goal step, the first stop of the cached route (no route progress is tracked) and the age of the advice. Old advice, or advice for another character, is marked and not shown as current; anything Atlas does not know stays unknown. **Bags** is the inventory page, then **Goals** and **Session**. **More** lists every other page (Today, Agenda, Shopping, Raid prep, Sell, Characters, Professions, Timers, Guide, Settings, Atlas hub, Route and Craft queue); on those pages the More tab is highlighted and **< Back to More** returns to the list.

Left-click the minimap launcher to open the **Atlas hub**, right-click for **Settings**. You can drag or hide the launcher. LibDataBroker and LibDBIcon are used only if already present; nothing is bundled or required.

| Panel | Shows | Needs |
| --- | --- | --- |
| Atlas hub | Last local export generation and time; status, age and expiry of the Agenda, Shopping, Raid prep, Sell, Route, Targets and Mail caches | Nothing |
| Goals, targets, tooltip prices, farm pace and level splits | Fresh advice for the character you are about to play, in one step | [`Connector play <name>`](../integrations/connector.md#send-advice-to-the-game-for-one-character); the character page has the command under **Send to game** |
| Today | Cached item suggestions for this account, character and build | `Connector write-recommendations`, manual reload |
| Agenda | Upcoming items in your local time, with recorded source and status; optional login notice for items due in 24 hours (off by default) | `Connector write-agenda` |
| Shopping | Planned purchases minus bag gains; a reminder highlight at the auction house, never a query or purchase | `Connector write-shopping` |
| Raid prep | Assigned checklists and linked raid times; live bag counts and, if the client allows, bank counts. Cache lasts 6 hours | `Connector write-raidprep` |
| Sell | Keep and Post/Vendor advice. Optional merchant helper and auction-house Post helper (both off by default) mark bag slots; they never sell, buy or fill price fields | `Connector write-sell` |
| Route | TomTom waypoints from a Farming route; "Add to TomTom" if TomTom is loaded | `Connector write-route` |
| Targets | Restock and drop-attempt targets on item tooltips | `Connector write-targets` |
| Mail | Optional mailbox plan helper: planned quantities, copyable recipient name; never fills a field or sends | `Connector write-mail` |

**Cached market price trend.** The tooltip shows ↑, → or ↓ when your own scan history has prices on at least three days in the last seven days: above, within 5% of, or below the median for that source and market. The arrows are unverified in a live client.

**Level-up splits.** When you level, the addon prints how long the level took, if it has a played-time reading from this session. With a level-splits cache from the Connector (`write-level-splits`, [guide](../integrations/connector.md#in-game-level-splits)) it also compares with your best. You can hide the line in Settings. Unverified in a live client.

Generated caches are bound to account, character and game build, and expire (for example 6 hours for Shopping, Raid prep and Mail; up to 7 days for Agenda and Connector recommendations). An expired or non-matching cache is shown as unavailable. A missing price is not zero, and a missing Sell row is not a Keep recommendation. Keep generated caches private: they can contain reminder and goal labels. These cache workflows and the helpers' Classic API calls are unverified on Forever.

Bag gains and net purse movement are estimates of what was observed between snapshots. Moving items between storage can look like a gain. Timers whose time has passed are shown as inferred ready, not confirmed.

## Optional quality-of-life features

Go to **Settings → Quality of life**. Each setting is off by default. If Atlas detects a loaded addon with an overlapping feature, such as Postal, Leatrix Plus, Scrap or Vendor, it defers and tells you why in Settings.

| Feature | What to expect |
| --- | --- |
| **Inbox summary** | Shows collectible money and attachment slots in known loaded mail. It flags COD or debits by inbox position and warns about mail expiring within three days. Open the relevant messages and collect them yourself. |
| **Grey-item advice** | With Bags observation enabled, shows grey stacks by bag and slot with estimated vendor values. Suggestions require a matching, unexpired Sell v2 cache (`Connector write-sell`, then reload) and no Keep or Post advice. **Never sell** excludes that item ID from suggestions across this addon account; remove entries in Settings. Refresh the Sell cache after changing protections. Sell by hand using Blizzard's bags and merchant UI. |
| **Repair estimate** | Shows the Repair All quote and whether it exceeds your warning threshold. The threshold starts at 1 gold and does not limit or trigger spending. Use Blizzard's repair button yourself. |
| **Base item level in tooltips** | Shows the client's base item level when available. The separate cached vendor price module is unchanged. |

These features and the client APIs they use are [unverified on Forever](../decisions/0137-addon-qol.md#unverified-parts).

## SavedVariables and storage caps

The addon writes only `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua` plus per-character Atlas variables, and only when the client saves them (logout or `/reload`). Each observer has a hard cap and an eviction rule; the importer has its own limits. Examples (full list in [addon-storage-budget](../integrations/addon-storage-budget.md)):

| Section | Cap | When full |
| --- | --- | --- |
| Loot log | 2,000 rows (128 per window) | Oldest whole windows evicted |
| Farm sessions | 30 ended, 1 active; 64 loot rows per session | Oldest ended session dropped; extra loot marked truncated |
| Completed quests | 20,000 IDs (capped API scan, not a dated log) | Replaced as a snapshot |
| Items | 512 item IDs | Oldest evicted for a newer ID |
| Recipes | 8 books x 320 recipes | Oldest scanned book dropped |
| Mail / auctions | 256 attachment rows / 150 own listings | Marked partial when cut off |
| Journal | 120 markers | Oldest dropped |

Sections that have no current writer are **unbounded** by addon retention and are not cleaned automatically.

### Data controls

**Settings → Data** shows approximate entry counts across saved characters. You can confirm a 7-, 30- or 90-day prune by observation time, or clear one observation section. This keeps active farm sessions, and does not touch generated caches, other addons, or copies already imported into the app. Collection may refill cleared sections. Back up SavedVariables with the game closed first, then log out or reload to save.

**Reset** (Settings, confirmed) clears the addon's local observations and changes its import identity. It does not erase backups or already-imported app data. Disabling a category stops collection but does not erase earlier snapshots. Never edit SavedVariables while the game runs.

## Privacy

Observations stay local. Export files contain character names, local identifiers, observed assets and any notes you typed, so keep them private and avoid putting private information in notes. See [Privacy](privacy.md).
