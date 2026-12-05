# 0137 — Opt-in mailbox, merchant and tooltip helpers

**Status:** Implemented on the addon track; live-client verification and policy review pending.

## Context

The existing mailbox plan, merchant Sell panel and auction Post panel are manual aids. Postal, Leatrix Plus, Scrap and Vendor demonstrate where a small in-client convenience can save repetitive actions. The product master spec currently prohibits game automation; this slice implements only the narrowly scoped actions below at the user's request. Reconcile that policy and verify that the client and applicable platform rules allow these actions before release. There is no protected-action bypass, external input, auction automation, mail sending or guild repair.

## Decision

- Keep **Collect all**, grey-item sales, auto-repair and base item level as separate settings, all off by default. A supported overlapping addon that is loaded suppresses the feature while it remains loaded, even if previously enabled, and Settings names the reason. Coexistence checks addon load state, not its settings or private data. Keep the existing cached vendor price tooltip instead of adding a duplicate.
- **Collect all** starts on click in the inbox, scans the currently loaded messages from the bottom, and skips an entire message if COD is nonzero or a debit is reported. It makes one pickup at a time and waits for an inbox change consistent with the pickup, then pauses for half a second before rescanning. There is no retry after an unconfirmed pickup in the same visit. An attachment requires a known empty general-purpose bag slot; partial stack space and specialty slots are not assumed safe. No call deletes or returns a message, opens its body, or accepts a charge. Unlike helpers that explicitly clean the inbox, Atlas leaves any cleanup of fully collected messages to the client's normal behavior, including the client's decision to remove empty system mail. Atlas never reads or marks the text as read itself.
- **Grey-item sales** require a valid matched Sell v2 export and a complete live bag read. Only vendor-only item IDs are eligible, up to the exported quantity per ID in the current visit. A Keep row protects all copies because an export cannot identify a live stack. A Keep/Post conflict, a missing decision, or a local Never sell entry also prevents a sale. The export is a snapshot: newer Keep, gear-set or restock changes require a fresh export and reload. Each preview shows stacks and estimated live vendor proceeds and requires explicit confirmation; **Never sell** excludes the item ID for this addon account (up to 100 IDs, removable in Settings). Recheck the exact stack, cache, cursor, merchant goods tab visibility and buyback capacity before each attempt. Count every attempt toward the 12-stack visit cap and never intentionally displace an existing buyback entry. If the expected bag/buyback change is not seen, stop without retrying during that visit.
- **Auto-repair** checks at merchant open only. It attempts **Repair All** once with personal funds only, if the client confirms a positive bill within both the configured gold cap (1 gold initially, 0 disables spending) and the player's purse. No partial repair is attempted.

## Unverified parts

No builds, tests, CI or live client runs were performed for this slice. Check the following on the Forever client and any other supported Classic-era build. The addon checks API presence and rejects unreadable values; it does not bypass a disabled or protected action.

| Area | Verify |
| --- | --- |
| Inbox | `MailFrame`/`InboxFrame`, `MAIL_SHOW`, `MAIL_CLOSED`, `MAIL_INBOX_UPDATE` and `MAIL_FAILED` ordering and delivery; `GetInboxNumItems` visible/total counts and replenishment, `GetInboxHeaderInfo` money/COD/attachment layout (especially any non-COD debit semantics), `GetInboxItem` sparse slots, `ATTACHMENTS_MAX_RECEIVE`, `TakeInboxMoney`/`TakeInboxItem` permissions, and client cleanup of already-read, unread and system mail. A client that reports an ambiguous result stops collection. |
| Bags and merchant | Bag index/constants, modern or legacy container size, item and free-slot calls including bag-family semantics; `MerchantFrame`, `PanelTemplates_GetSelectedTab`/`selectedTab`, `MERCHANT_SHOW`/`MERCHANT_CLOSED`, `GetCursorInfo`, `C_Item.GetItemInfo`/`GetItemInfo`, `C_Container.UseContainerItem`/`UseContainerItem` merchant and protected-action behavior, `GetNumBuybackItems` timing and the 12-entry capacity. Review uses a client quote, not a guarantee of the final proceeds. |
| Repair | `CanMerchantRepair`, `GetRepairAllCost` return values and timing, `GetMoney`, and personal-only semantics of `RepairAllItems(false)`. |
| Coexistence and UI | Addon folder aliases and `C_AddOns.IsAddOnLoaded`/`IsAddOnLoaded`, `C_Timer.After`, frame construction and visibility, combat cancellation, and the existing tooltip hook with the base item level return from `GetItemInfo`. |
