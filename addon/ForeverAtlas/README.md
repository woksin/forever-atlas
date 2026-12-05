# Forever Atlas addon

Forever Atlas is a free, open-source, local snapshot and farm journal addon for World of Warcraft Forever. It also displays optional cached advice from the Forever Atlas companion. This is an independent project, not affiliated with Blizzard Entertainment. **The addon and its candidate TOC interface (`16001`) have not been verified in a live Forever client.**

## Install and observe

1. Extract the `ForeverAtlas/` directory into `Interface/AddOns` under the Forever client folder. The result should be `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc`. For a development install, copy this entire source directory there, including the empty `Generated/Recommendations.lua`, `Generated/Agenda.lua`, `Generated/Shopping.lua`, `Generated/RaidPrep.lua` and `Generated/Sell.lua`. Restart the client after a new install or any TOC file-list change. Do not point a live install at a release checkout.
2. Enable the addon and log in to each character you want to observe. Check your client's interface number with `/dump select(4, GetBuildInfo())` if supported. Open the personal bank, mailbox, your profession windows, raid information panel and own auction listings to expose the corresponding client data. A section can remain unknown or partial if the API or data is unavailable. A previously observed section is a snapshot, not a live reading.
3. To import, run `/fatlas export`, then log out or use the game's normal `/reload` when convenient. Select `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua` in the companion's manual import. The client writes the file; the addon does not write or upload it. Changed observations also advance the generation when the client logs out or reloads. Re-import of the same generation is a no-op.

| Command | Action |
| --- | --- |
| `/fatlas` | Open Today; drag the title bar to move the window. |
| `/fatlas status` | Report schema, generation, collection coverage and age for the current character. |
| `/fatlas session` | Start, pause, resume or end a manual farm session; add local costs and notes. |
| `/fatlas export` | Prepare an export and show instructions; it does not reload or sync. |

Left-click the minimap launcher to open **Atlas hub** and right-click for **Settings**. Drag the launcher around the minimap to reposition it; its position is saved. You can hide it in Settings and reopen Settings through `/fatlas`. When both LibDataBroker and LibDBIcon are available at runtime, Atlas registers with them; otherwise it uses its own button. No libraries are bundled or required.

**Atlas hub** shows the last local SavedVariables export generation and time, plus the status, age and expiry of the Agenda, Shopping, Raid prep and Sell caches. Select a cache row to open its tab. Absent, invalid and unmatched caches do not expose timestamps. A local export generation is not a Connector delivery or sync receipt.

Window scale, collection categories and tooltip modules are configurable under Settings. The tooltips defer overlapping lines to detected Auctionator, Syndicator or Alts Forever rather than reading their private data. Bag gains and net purse movement are estimates of what was observed between snapshots, not proof of loot, sales or profit. Moves across storage can appear as gains; older storage snapshots can overlap with newer ones. Timers from older observations that have passed are inferred ready, not confirmed. Cached advice and prices are not live and are unavailable without compatible generated data for this character and account.

After the companion's Connector writes a Today export, reload manually and open **Today** (`/fatlas`) on the matching account, character and game build to see cached item suggestions. An expired or unmatched file is unavailable. A missing copper value is not zero; these suggestions do not supply guide steps, tooltip prices or farm valuations. Installing the addon alone ships an empty cache. The write-and-reload workflow still needs live Forever client verification.

To see upcoming dates in **Agenda**, use the companion's Agenda export for your character and have Connector write `Generated/Agenda.lua`. Reload manually. The panel shows cached generation time, item times in your client's local time, and the status and source recorded at export. An expired or unmatched cache is unavailable. In Settings, you can opt into a login notice that counts the matching cache's non-stale items due in the next 24 hours; it is off by default. Keep this cache private: it may contain reminder and gold-goal labels. The workflow is not verified on a live Forever client.

For **Shopping**, export a character or workspace plan from Workshop and use `Connector write-shopping --from <relative-json>`. After a manual reload, the Shopping tab shows the generation time and the planned purchases for the matched character. Net gains over its exported bag counts reduce the quantities remaining. If live counts are unavailable, the tab shows the exported quantities. The auction-house highlight is a reminder only; the tab never queries or buys anything. Keep this cache private. This workflow and the live bag read are not verified on a Forever client.

For **Raid prep**, download a character’s export from the companion’s Agenda page and run `Connector write-raidprep --from <relative-json>`, then reload manually. The cache expires after six hours. The tab shows assigned checklists and any linked raid times, with live bags and client-reported bank counts where available; satisfied item rows are green. Manual checks show their exported state and can only be changed in the companion. The optional login reminder for upcoming linked raids is off by default. Keep the cache private. This workflow and the client’s bank-count support are unverified.

For **Sell**, download the character's Sell export, run `Connector write-sell --from <relative-json>`, then reload manually. The Sell tab and tooltips use the matched, unexpired cache. It includes Post and Vendor with their exported unit values, but does not include Keep decisions or detailed reasons. A missing row is not a Keep recommendation. Verify the stack, action and price manually.

Item tooltips can show **Needed by** lines for raid prep templates and the character or workspace shopping plan, plus cached Sell actions. Each line shows cache age. When live stock cannot be read, a raid line shows the requirement with stock unknown, and a shopping line shows the exported quantity. The new lines have separate switches under Settings → Tooltip modules. Up to four cache entries show normally; hold Shift when hovering (re-hover if needed) for up to ten. More assignments are available in Raid prep.

## Privacy and reset

By default observations are local. The addon does not use an external network, take game actions, read private chat or third-party databases, store mail text or sender names, or collect credentials. Export files contain character names, local identifiers, observed assets and any notes you entered. Keep them private and avoid adding private information to notes. Only share or import data you consent to share. Disable collection by category in Settings; this does not erase earlier snapshots. To clear this addon's local observations, use the confirmed reset in Settings, then log out or reload to let the client write the change. Enabled collection can start again immediately. Reset changes the local import identity and does not erase backups or already imported data. Back up the account and per-character Atlas SavedVariables while the game is closed before an upgrade or manual removal. Do not edit SavedVariables while the game is running.

Source and issue tracker: the Forever Atlas repository. See `docs/integrations/` in the source checkout for synchronization contracts and the release checklist.
