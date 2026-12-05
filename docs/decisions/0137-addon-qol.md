# 0137 — Read-only mailbox, merchant and tooltip helpers

**Status:** Implemented on the addon track; live-client verification pending.

## Context

Postal, Leatrix Plus, Scrap and Vendor show where inbox and merchant workflows can benefit from better information. The [product master spec](../product/MASTER_SPEC.md) is binding: the task constraints and §2.1 prohibit game automation, §11.6 requires players to perform transactions manually, and §11.14 prohibits automated clicks or input to the game. Earlier versions of this slice attempted mailbox pickups, bulk grey sales and repair; those actions were removed before merge. An opt-in or an Atlas confirmation is not permission to call a game action API. Any transaction must be completed by the player using the game's own controls.

## Decision

- **Inbox summary** totals known collectible copper and occupied attachment slots from loaded mail. It excludes messages with COD or a debit and flags their inbox positions, not sender or message text. It warns about loaded mail expiring within three days and marks incomplete reads. The player opens and collects each message in the Blizzard inbox. Atlas does not touch mail contents, mark messages read, take money or items, accept COD or delete mail.
- **Grey-item advice** lists poor-quality stacks in bags with their locations, vendor estimates and totals. A stack is suggested only when the bag read is complete and a current, matching Sell v2 cache has Vendor advice covering the stack quantity. Keep (including exported gear-set and restock protections), Post, and the local Never sell list disqualify the entire item ID; missing or stale advice is not clearance. Never sell covers up to 100 IDs for this addon account and is editable in Settings. Refresh the export after changing protections in the companion. Estimates and highlights are informational, not guarantees or safeguards on manual sales; the player sells through Blizzard's merchant UI.
- **Repair estimate** displays the client's Repair All quote and whether it is above the player's warning threshold (1 gold by default). The threshold only changes the warning; it is not a spending limit. The player decides whether to use Blizzard's repair button.
- **Base item level** remains an optional tooltip line. The existing cached vendor-price module is unchanged. Each helper is independently off by default. Atlas defers to known loaded overlapping addons and names the reason in Settings; it reads neither their preferences nor private data.

## B-433: QoL coexistence

Each folder name in this table is **unverified on a Forever install**. The in-game check passes exact folder names to the guarded `C_AddOns.IsAddOnLoaded` or legacy `IsAddOnLoaded` API on `ADDON_LOADED` and `PLAYER_LOGIN`. It does not infer a match from titles, prefixes or the absence of a known name.

| Addon | Candidate folders (unverified) | Atlas helper deferred while loaded |
| --- | --- | --- |
| Leatrix Plus | `Leatrix_Plus`, `Leatrix_Plus_Classic` | Grey-item advice, repair estimate, item-level line and the existing mailbox summary deferral |
| Scrap | `Scrap` | Grey-item advice and repair estimate |
| Dejunk | `Dejunk` | Grey-item advice |
| Bagnon ItemLevel | `Bagnon_ItemLevel` | Item-level line (Bagnon alone does not trigger this deferral) |
| SpecBisTooltip | `SpecBisTooltip` | Item-level line |
| TipTac / TipTac Reborn | `TipTac`, `TipTacReborn` | Item-level line |
| TinyTooltip | `TinyTooltip` | Item-level line |

In-game Settings names the loaded addon that takes precedence without changing the player's preference. The app's compatibility center matches these exact installed folder names case-insensitively in the existing report and explains the possible deferral. A scan cannot show whether an addon is loaded. Neither check reads third-party preferences or private data. Unlisted addons or alternate folder names may still overlap; a missing match is not proof of absence.

## Unverified parts

No builds, tests, CI or live-client runs were performed for this slice. All game API reads are guarded; verify these specifics on Forever and any other supported Classic-era client:

| Area | Verify |
| --- | --- |
| Inbox | `MailFrame`/`InboxFrame`, mailbox event order including `MAIL_INBOX_UPDATE`, `GetInboxNumItems` loaded/total counts, and `GetInboxHeaderInfo` returns for money, COD, any debit, expiry and attachments. Confirm `ATTACHMENTS_MAX_RECEIVE` and sparse `GetInboxItem` slots on the count fallback. |
| Bags and merchant | Merchant window and event timing, modern/legacy container reads, poor quality and vendor price from `C_Item.GetItemInfo`/`GetItemInfo`, item-cache events, and refresh after a manual sale. Verify layout alongside the existing Atlas merchant helper. |
| Repair | `CanMerchantRepair`, `GetRepairAllCost` and its validity flag, and updates after a player repairs or durability changes. |
| Coexistence and UI | Addon folder aliases and `C_AddOns.IsAddOnLoaded`/`IsAddOnLoaded`, frame visibility and timing (`C_Timer.After`), and the existing tooltip hook with base item level from `GetItemInfo`. |
