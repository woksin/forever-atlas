# ADR 0150: Gold goal feasibility against the ledger, farm rates and liquid stock

## Status

Accepted. Not built, tested or run; the generated Arc proxy (`Feasibility.ts`, `GoldFeasibilityVerdict.ts`) and live behavior are unverified.

## Context

A gold goal with a deadline ([ADR 0034](0034-gold-goals-composed-on-read.md), goal tree [ADR 0143](0143-goal-tree.md)) already shows the gold needed per day and one ledger pace over the player's chosen window. Backlog B-333 asks whether the deadline is realistic, using three kinds of evidence: realized ledger cash, rates from finished farm sessions and stock the Sell advisor would sell ([ADR 0147](0147-sell-through-adjusted-profit.md)).

These sources overlap. Raw gold, sales and costs recorded on a farm session are ledger lines, so farm cash is already inside the ledger pace. Selling stock produces future ledger cash, and a past pace that includes auction sales already assumes that selling continues. Adding the three together would count the same gold up to three times.

## Decision

Add a computed, read-only query, `FeasibilityOfGoldGoals`, for open gold goals whose deadline is ahead and whose target is not yet reached. It adds no events and stores nothing.

**The sources are never summed.** The verdict compares the required gold per day with the ledger pace only, because the ledger is the one source that holds all realized cash. Farm rates and liquid stock are shown beside the verdict as two separate answers to "what could close the gap", each stated as not added to the ledger pace.

- **Required per day** is the existing figure: remaining gold over whole days left, rounded up. It is unknown when gold in scope was never observed.
- **Ledger pace** is the net of counted, non-sample ledger lines in the goal's character scope over 7, 14 and 30 days, each divided by its days. A window is used only if recorded history in scope starts at or before the window's start and the window holds at least 3 cash flows. Without the first rule, days before any record existed would read as days without income. The pace is the range from the lowest to the highest usable window; each window is shown with its cash-flow count. The goal's own pace window keeps its existing line and status and is not part of this range.
- **Verdict:** *on pace* when the whole range is at or above the requirement; *behind pace* when the whole range is below it, with the gap as a range (requirement minus the high and low ends); *may fall short* when the requirement lies inside the range, with the gap as "up to"; otherwise *not enough evidence*, stating the cash flows and days of history found and the floors.
- **Farm rates** are the lowest, median and highest realized gold per hour of ended, non-sample sessions in scope from the last 30 days, with the session count; at least 3 sessions, else "not enough evidence". The hours per day that farming alone would need to cover the requirement are derived from the rate range. No daily gold figure is derived from farm rates, because play time per day is not observed.
- **Liquid stock** is the stacks in scope that the Sell advisor would vendor, or post on a real (non-fixture) quote. The high end is the advisor's proceeds scenario for every stack (after-cut proceeds when deposit loss is unknown). The low end counts vendor proceeds in full, the sell-through adjusted value for posted stacks that have one (floored at zero and capped at the high end), and nothing for posted stacks without enough sale outcomes. The stack counts behind each end are shown. Stock is a one-off amount: it is shown as the range the requirement would drop to if it sold, never as a rate.
- The existing gold goal status (`OnTrack`, `Behind`, …), Today's "behind" signal and deadline notifications are unchanged. The feasibility verdict is a second, advisory reading and takes no action in the game.
- The full note is on the gold goal row on Ledger (the gold goal detail); the goal tree row for a linked gold goal shows the verdict line only. English and Norwegian Bokmål.

## Consequences

Sample ledger lines and sample farm sessions are excluded, fixture quotes are never used and the sell-through estimate refuses demo workspaces. A demo workspace or one containing demo characters is labeled "Demo data" on the note.

The 3-flow, 3-session, 7/14/30-day and 30-day values are display floors chosen here, not game rules. Three cash flows are thin evidence; the count is shown so the player can judge. The window rule means a workspace with less than 7 days of ledger history has no verdict.

The two readings can disagree: the existing status projects from the player's window, the verdict from fixed windows. Both show their basis.

The query is computed on read, not live. The screens ask again when the goal, its observed gold or its counted cash flows change, and on the gold overview's five-minute re-evaluation; a new price import or sale outcome alone does not refresh the stock figure until then. Each read evaluates the Sell advisor for the whole workspace once, only when at least one dated open goal exists.

`SellAdvice.ListingQuoteFor` became internal so the estimate is built the same way as on the Sell advisor.
