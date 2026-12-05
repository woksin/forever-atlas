# ADR 0142: Estimate sell-through from observed Journalator outcomes

## Status

Accepted for B-104 (§11.6). Build, generated Arc proxies and runtime behavior are unverified.

## Context

| Source | Evidence already available | Why it is or isn't used |
| --- | --- | --- |
| Journalator import (Settings → Journalator auction log) | Dated seller and buyer invoices, explicit `expired` and `cancelled` failures, and posting rows with optional asks. Players confirm the source-to-roster character mapping. | The three seller outcomes can be counted from the existing `JournalatorLogBook`. Purchases and postings are not outcomes. |
| ForeverAtlas `auctions`, Syndicator and BagSync → Market → My auctions | Retained observations of owned listings, with scheduled ends when available. Only Forever Atlas retains buyouts. Syndicator lacks a scan time; BagSync records its last scan time but removes ended listings without keeping their outcome. | A listing can disappear for multiple reasons. Passing the scheduled end does not confirm expiration. No supported link from these snapshots to Journalator outcomes. |
| ForeverAtlas `auctionMail` → Ledger | Seller proceeds (including pending invoices) and won-purchase invoices. The observer does not record unsold returns. | Cannot measure expirations or cancellations. Sales can overlap Journalator; adding these invoices could double-count sales and favor success in the sample. Mail expiry is not listing expiry. |
| Generic inbox and outgoing mail | Inbox attachments, money and expiry hints; outgoing transfer observations. Subjects are not retained as outcome evidence. | No typed auction results. |
| Manual Ledger entries, trades and farming sales | Recorded cash movements or fills. | Not a consistent sample of listing outcomes, and may duplicate imports. |
| Auctionator, Auctioneer, Auction House DataBase and other Market sources | Price snapshots or series, not personal sale/failure logs. TradeSkillMaster has no import adapter ([ADR 0114](0114-local-addon-price-sources.md)). | Asking prices and market snapshots do not establish an owner's outcomes. |

## Decision

- Read the existing Journalator workspace log and current roster through a new live query; no event, reducer, import or storage changes. Ignore demo workspaces and logs outside the workspace roster. Market → Selling honors its character and item search filters. Market item detail shows the selected workspace's history for that item ID, independent of the price-source market.
- Count one observation per imported outcome row, not per unit, within the rolling last 30 days by log timestamp. The timestamp is when the legacy Journalator mail monitor logs the row, not posting or settlement time. The existing import deduplicates reimports. Do not include pending mail, open listings, purchases or postings. Use base item IDs where present. For name-only rows, use a case-insensitive, trimmed name if it maps to a single base item ID in the workspace's imported logs. Otherwise keep a labelled name-only group; it has no expiry estimate and does not feed item-ID views or the advisor. Name matching within imported evidence is not variant identification.
- Show sold, expired, cancelled and total sample size. Observed sell-through is `sold / (sold + expired + cancelled)`. For identified items with at least **10** outcomes, show the same sample's `expired / (sold + expired + cancelled)` as an all-price expiry estimate. Below the threshold, show “Not enough observations.” Without outcomes there is no rate. Ten outcomes is a display floor, not a guarantee of representativeness.
- Do not estimate by price band or offer a probability at an entered price. Journalator postings and outcomes lack a shared listing ID and historical market reference; a sale's realized amount is not the original ask, and failures lack a comparable price. The all-price result is a partial historical sample pooled across markets and cannot be interpreted as a calibrated probability for a particular new listing. Advisor evidence is read-only; rules, rankings, exports and addon advice are unchanged.

## Follow-up

Verify whether the Forever client exposes a reliable typed auction-return signal or localized AH mail subjects that distinguish expired from cancelled. If viable, use a new, private observation format with stable listing IDs and timestamps, without storing raw mail subjects or correspondents. Correlate postings and outcomes and capture a same-market reference at posting before attempting price-band estimates. Do not merge sources until overlaps can be resolved.
