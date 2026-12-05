# ADR 0146: Sell-through by price band from matched listings

## Status

Accepted. Not built or run; generated Arc proxies, the replay of the new reducer and live Forever behavior are unverified.

## Context

[ADR 0142](0142-sell-through.md) counts sold, expired and cancelled auctions per item but declined price bands: an outcome carried no listing price and no market reference from listing time. The question is whether an outcome can be tied to a listing price reliably enough.

| Option | What it would give | Verdict |
| --- | --- | --- |
| (a) Match outcomes to listings already observed (`auction-listings-observed`, retained in the event log) | Buyout, stack size and auction ID per own listing where the client offers the modern owned-auctions API; sale invoices carry the realized price and quantity | **Chosen.** No new capture; history exists for past imports. |
| (b) Addon records each post with a local listing key | An exact post time and price | Rejected for now. It needs a hook on posting, a new section and storage budget, and returned mail still carries no listing key, so returns would be matched by the same heuristic as (a). |
| (c) Journalator postings | Post time, stack size and buyout per posting; failures carry item and stack size | **Chosen for Journalator outcomes**, with the same rule. Journalator has no listing ID either. |

Limits that shape the rule:

- No source links an outcome to a listing ID. Atlas return mail has no stack size and no price. Atlas mail time is when the mail was first seen, not when the auction ended.
- A listing is first *seen* when the player opens their auctions, which can be after posting. Legacy clients give no auction ID or buyout, so they yield no listings.
- Market value exists only where a price source observed the item in the character's market.

## Decision

Add a read model and a query; no existing event type changes and the addon is unchanged.

- **`ObservedListingLog`** (new reducer, keyed by character, workspace-scoped) retains own listings from `auction-listings-observed` that have an auction ID, a buyout and a quantity, with first and last seen times. It keeps at most 400 listings per character and drops those last seen more than 40 days before the newest. A listing whose stack size or buyout differs under the same auction ID replaces the earlier one.
- **Outcomes** are exactly those of ADR 0142 (roster, 30-day window, per-character source precedence, item identification), for one item ID.
- **Candidates.** A listing can explain an outcome when all hold:
  1. same character, same item, same source family: Atlas mail outcomes against addon-observed listings, Journalator outcomes against Journalator postings;
  2. it was listed (first seen, or posted) at or before the outcome time, and was not seen after it;
  3. it was last seen at most **72 hours** before the outcome time (the longest auction, 48 hours, plus a day for the mail to be seen);
  4. if the outcome reports a stack size, the sizes are equal;
  5. for a sale, the realized price equals the listing's buyout. A sale won by a lower bid is not matched.
- **Band of a listing.** Unit buyout (buyout ÷ quantity) relative to the market value at listing time: at most 90%, above 90% up to 110%, above 110%. Market value is the lowest ask per unit in the character's market (region, ruleset and faction, as in My auctions) from the latest retained non-fixture observation at or before the listing time, if it is at most **24 hours** older and has an ask. Otherwise the listing has no market value.
- **Ambiguity → unknown.** An outcome enters a band only if every candidate gives the same band. It is **price unknown** when it has no candidate, when candidates disagree (including a mix of banded and no-market-value candidates), or when the character has more outcomes with candidates than distinct candidate listings for that item and source (some outcomes then came from listings that were never observed, so all of them are unknown). When every candidate lacks a market value the outcome is counted as **no market value**. Neither group is in any band. Nothing picks "the most recent" listing between differing candidates.
- **Display.** Market item detail shows the three bands with sold, expired, cancelled and total, plus the excluded counts. A band's sell-through, `sold / total`, is shown only from **10** outcomes in that band (the ADR 0142 floor); below it there is no estimate. Demo workspaces, sample rows and fixture prices are excluded.

## Consequences

- Coverage is deliberately low. Atlas returns are matched only when the candidates agree, mail read more than 72 hours after the listing was last seen is unknown, and only listings the player happened to view are known. Fast sales are less likely to have been seen as listings than slow expiries, so the matched sample is biased and is not a probability for a new listing.
- The lowest ask can include the player's own listing, which pulls an undercutting listing toward the middle band. For Atlas listings the reference is from first-seen time, not posting time.
- Results can change as later imports arrive: a listing seen again after an outcome stops being a candidate.
- The Sell advisor does not show bands yet; rules, rankings and exports are unchanged. A per-row lookup needs a workspace-wide variant of the query that does not read every item's price history.
- A stack size on Atlas return mail (an additive addon field with a new event) would narrow candidates; a listing key captured at post time would still not appear on returned mail.
