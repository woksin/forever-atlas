# 0162 — Derive the Today login route from saved evidence

## Status

Accepted. Not built, tested or run.

## Context

B-329 explains what a character could do; B-370 answers which character to log into first. Most checklist chores have neither a comparable gold value nor an observed duration. A character can have multiple reasons for a visit without all of them fitting into the same session.

## Decision

- Build one stop per workspace character from Agenda's recorded timers, reminders, mail and durability, the login checklist's bag and Today rows, and observed own auctions. Reuse the advisor's current market, ranking and applied session length. Read bag capacity in one workspace-scoped live query over the existing model.
- Rank fresh stops by urgency: upcoming known expiries first, then due chores, upkeep and finally eligible Today picks. Earlier deadlines and Today rank break ties in their respective tiers. Display the leading reason and keep additional reasons expandable. Unknown capacity alone does not justify a visit. Stale or otherwise uncertain evidence may prompt verification, not a claim that a timer, listing or item is still available. Verify-only stops are not budgeted; characters with stale data go last.
- Count the high end of each estimate toward the available minutes, in rank order. A stop that does not fit does not make the remaining budget unavailable to shorter stops. Estimate a character switch at one to two minutes and a first chore or check at one to three minutes. For a Today pick use its existing duration, with a 50% planning allowance at the high end instead of the chore estimate. These ranges do not cover every reason, travel or a lockout run and are not timings measured in game.
- Use the existing 24-hour mailbox window and fresh own auctions ending within four hours or currently undercut according to a fresh comparable ask. The active-listing query is supplemented by the [B-367 worklist](0163-a-own-auction-relist-worklist.md) for retained listings whose scheduled end has passed. A passed scheduled end is a reason to check, not confirmation of an unsold return; stale evidence stays verify-only. Do not infer a sale, return or expiry from absent data.
- Main is a final role-based tie-breaker, after urgency, expiry, the rank of Today picks and freshness (see [ADR 0169](0169-character-roles.md)).
- The route is derived, read-only and localized in English and Norsk bokmål. It adds no events, schema, fixtures, saved state or automated game actions.
