# ADR 0142: Estimate sell-through from observed auction outcomes

## Status

Accepted for B-104 (§11.6), including the Atlas auction mail follow-up. Build, generated Arc proxies and live Forever behavior are unverified.

## Context

| Source | Evidence already available | Why it is or isn't used |
| --- | --- | --- |
| Journalator import (Settings → Journalator auction log) | Dated seller and buyer invoices, explicit `expired` and `cancelled` failures, and posting rows with optional asks. Players confirm the source-to-roster character mapping. | The three seller outcomes can be counted from the existing `JournalatorLogBook`. Purchases and postings are not outcomes. |
| ForeverAtlas `auctions`, Syndicator and BagSync → Market → My auctions | Retained observations of owned listings, with scheduled ends when available. Only Forever Atlas retains buyouts. Syndicator lacks a scan time; BagSync records its last scan time but removes ended listings without keeping their outcome. | A listing can disappear for multiple reasons. Passing the scheduled end does not confirm expiration. No supported link from these snapshots to Journalator outcomes. |
| ForeverAtlas `auctionMail` | Seller and buyer invoices, plus expired/cancelled returns in section v2. | Use completed seller invoices and returns as a fallback. Purchases and pending sale notices are not outcomes. Mail expiry is not listing expiry. |
| Generic inbox and outgoing mail | Inbox attachments, money and expiry hints; outgoing transfer observations. Subjects are not retained as outcome evidence. | No typed auction results. |
| Manual Ledger entries, trades and farming sales | Recorded cash movements or fills. | Not a consistent sample of listing outcomes, and may duplicate imports. |
| Auctionator, Auctioneer, Auction House DataBase and other Market sources | Price snapshots or series, not personal sale/failure logs. TradeSkillMaster has no import adapter ([ADR 0114](0114-local-addon-price-sources.md)). | Asking prices and market snapshots do not establish an owner's outcomes. |

## Decision

- Combine the workspace roster, Journalator log, Atlas auction invoice read model and a separate read model for unsold returns. Exclude sample data, demo workspaces and characters outside the roster. Market → Selling honors its character and item search filters. Market item detail shows the selected workspace's history for that item ID, independent of the price-source market.
- Count one row per outcome, not per unit, within a rolling **30-day** window. Journalator uses log time; Atlas uses first observed mail time. Neither is posting time, and the two can differ even for the same listing. Open listings, purchases, postings, pending sales and disappearance are not outcomes.
- **Source precedence:** if a character has any Journalator sale, expiry or cancellation in the window, use only Journalator for that character throughout the window. Otherwise use Atlas completed sales and returns for the character, but only if at least one Atlas expiry or cancellation was observed in that window. A sales-only log (including older addon imports) is not evidence that all auctions sold. Decide before any item filter, across all items and markets; a Journalator row for a different item still suppresses Atlas for that character. This deliberately trades coverage for no cross-source double counting. Different characters can contribute different sources to the same item; the table and advisor label the contributing source(s).
- Group by base item ID. For a name-only row, resolve the trimmed case-insensitive name only if evidence in the workspace's imported auction logs maps it to a single ID. Otherwise keep a name-only group; it has no expiry estimate and does not feed item-ID views or the advisor. Name matching is not variant identification.
- Show sold, expired, cancelled and total sample size. Observed sell-through is `sold / (sold + expired + cancelled)`. For identified items with at least **10** outcomes, show the same sample's `expired / (sold + expired + cancelled)` as an all-price expiry estimate. Below the threshold, show “Not enough observations.” Without outcomes there is no rate. Ten outcomes is a display floor, not a guarantee of representativeness.
- Do not estimate by price band or offer a probability at an entered price. Journalator postings and outcomes lack a shared listing ID and historical market reference; a sale's realized amount is not the original ask, and failures lack a comparable price. The all-price result is a partial historical sample pooled across markets and cannot be interpreted as a calibrated probability for a particular new listing. Advisor evidence is read-only; rules, rankings, exports and addon advice are unchanged.

## Atlas mail follow-up

Use the localized `AUCTION_EXPIRED_MAIL_SUBJECT` and `AUCTION_REMOVED_MAIL_SUBJECT` templates present in [Classic-era UI strings](https://github.com/tekkub/wow-ui-source/blob/1.12.1/FrameXML/GlobalStrings.lua), with guarded mailbox reads. Require an unambiguous subject match, non-replyable mail and a readable returned attachment; store the item, not the subject or correspondent. No in-game actions are taken. The templates and header/attachment behavior are unverified on live Forever. Missing or unreadable evidence is skipped. See the [SavedVariables contract](../integrations/addon-savedvariables-v1.md).

The additive `auctionMail` v2 section retains v1 `records` and adds `returns`. Return events are `PersonalAuctionExpiryObserved` and `PersonalAuctionCancellationObserved`, independent of existing sale/purchase events and not cash flows. Reimports address the same workspace/character/mail record ID and do not change the first retained observation. This key identifies observed mail, not a listing. There is no exact cross-device mail identity or posting-to-outcome link. Correlate stable listing IDs and capture a same-market reference at posting before attempting price-band estimates.

## Price bands follow-up

[ADR 0146](0146-price-band-sell-through.md) supersedes the "do not estimate by price band" decision for market item detail only. Outcomes are matched to own listings observed by the addon or to Journalator postings; an outcome without one unambiguous band stays "price unknown" and out of the bands. The all-price counts, source precedence, window and 10-outcome floor above are unchanged, and there is still no probability at an entered price.
