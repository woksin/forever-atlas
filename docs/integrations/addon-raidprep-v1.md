# In-game raid prep cache (schema 1)

The companion's **Agenda** page offers **Addon raid prep export** next to the Agenda export. Select an imported character and enter its original local addon character key from SavedVariables (not the app's digest). The download is `raidprep.json`. It contains only that character's assignments in the selected workspace; demo characters and imports from other sources are not eligible. Assignments use their saved template name, filtered item requirements, and manual check states as described in [ADR 0061](../decisions/0061-raid-prep-assignments-and-observed-readiness.md). A linked plan uses the plan name, time and cancellation state at export, not a guessed raid schedule. The export does not regenerate or change assignments.

## Wire format

`POST /api/progression/raid-prep/export` takes `workspaceId`, `characterId` (the app roster ID), and `characterKey` (the local addon key). It returns no-store JSON or refuses the export. Field names are camelCase. Omitted optional quantities are **unknown**, not zero. All times are UTC Unix seconds. Quantities are nonnegative safe integers (at most 2^53−1); required quantities and item IDs must be positive.

| Object | Fields |
| --- | --- |
| Root | `schema: 1`, `generatedAt`, `expiresAt` (six hours after generation), `scope`, `items` (assignment array). |
| Scope | `workspaceId`, `accountAlias` (the imported addon account token), `characterKey` (original key), `market: "raidprep"` (a cache identifier, not a market), `build` (exact imported build). |
| Assignment | `templateName`, `source: "raid-prep-assignment"`, optional `raid`, `items` (item requirements), `manualChecks`. |
| Raid | `name`, `plannedAt`, `cancelled`. Absent when the assignment has no readable linked plan. |
| Item | `itemId`, `name` (the app's assignment label, not an in-game lookup), `requiredQuantity`, optional `observedQuantity`, `holdings`. The total sums known quantities in the breakdown, including stale counts and mail. It can be partial and is not a readiness result. |
| Holding | `location` (one each of `bags`, `bank`, `mail` in that order), optional `quantity`, `knowledge` (`known`, `stale`, `unknown`), optional `completeness` (`complete`, `partial`, `unknown`), `observedAt` and import `source` where present. Zero is only exported for a complete observation. No other characters, equipped items or auction listings count. |
| Manual check | `text`, `isChecked` (boolean). Row order is preserved. |

An export can be empty. Each assignment has up to 50 item requirements and 50 manual checks; the export refuses more than 300 combined assignment headings, item requirements and checks, or more than 256 KiB of JSON. It does not silently cut off a checklist. Labels are plain text. Keep the cache and its scope private; they may identify an account and character and contain private raid and checklist labels.

## Install the private cache

Run `Connector write-raidprep --from <relative-json>`. Set `raidPrepInputRoot` in Connector's settings to the approved absolute input directory and `raidPrepScope` to the exact `scope` object from the export. As for [Agenda](addon-agenda-v1.md), configure the paired `workspaceId`, `wowRoots`, and the approved installed `addonDirectory`. The installed TOC must declare `Generated/RaidPrep.lua`.

Connector rejects an unmatched scope, unsupported schema, future generation time or expired cache. The shared guarded writer confines input and output paths and atomically replaces only `Generated/RaidPrep.lua` with a single data assignment, `ForeverAtlasRaidPrep = { ... }`, using escaped Lua literals. The generated Lua is capped at 1 MiB. The release package contains only `ForeverAtlasRaidPrep = { schema = 1 }`; packaging refuses a private cache. Connector does not contact the app, write SavedVariables or reload the game.

## In game

Reload manually and open **Raid prep** from `/fatlas`. The tab is unavailable on an unmatched account, character or build, or after expiry. The tab shows one assignment per page and displays plan times in the client's local time. Remaining quantities use the guarded client `GetItemCount` pattern used by Shopping. With bank observation enabled, the addon tries the same call with `includeBank` set and labels bank coverage only if the client reports additional units. Older clients may ignore the argument. Otherwise counts are labeled bags only; if the bag count is unavailable, there is no live remaining quantity. Zero remaining is green, based on the live count, never on the cached stock or manual checks. Each assignment compares its own requirements to the same available stock; it does not reserve items across raids.

Manual checks are read-only and show their exported state. Change them in the app and export again to update the cache. A Settings toggle (off by default) enables a single login line counting cached assignments linked to non-cancelled raids starting in the next 24 hours. Unlinked assignments never trigger it. There is no automated gameplay. Packaging, the client count API (especially `includeBank`), and the end-to-end workflow have not been verified.
