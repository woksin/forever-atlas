# 0166 — Mail routing capacity guard

## Status

Accepted. Edit-only; not built, tested or run. See [STATUS](../STATUS.md).

## Context

A planned mail route can overwhelm a recipient's bags even when each sender's items appear ready. Existing character storage observations hold dated free slots, independently of inventory quantities. They do not establish mailbox capacity.

## Decision

- The live Inventory → Mail routing plan reads `CharacterStorageCapacity` and the observed item catalog for the same workspace. Leave out sources and destinations with `RetiredAt` ([ADR 0160](0160-character-identity-links-and-archive.md)); keep existing binding, scope and reserve rules.
- Compare each recipient's combined demand across all otherwise mailable sender lines against its observed general-purpose free slots. Estimate whole stacks per line from observed stack size without assuming merges between lines or with occupied recipient slots. A one-unit line needs one slot even without a known stack size. Otherwise, missing stack size leaves the estimate unknown, with at least one slot per line for warning about definite shortage against that lower bound.
- Count neither keyring nor restricted bag slots. Incomplete general-slot coverage or unknown free counts leave that total unknown; partial main-bank evidence is shown separately. Ignore stale (older than seven days), undated and future-dated counts for readiness. Show the underlying observation age or lack of a usable date.
- Only an estimate that fits the recipient's observed bags is shown as ready on the web plan. Bank room is not mailbox room: flag the need to make room in bags first, report an estimated shortage against both observed totals, or show unknown when the available evidence cannot settle the check. No route is resized or sent automatically.

## Consequences

No events, fixtures, or addon protocol changes. Warnings are advisory and localized in English and Norwegian Bokmål. The export still carries the existing binding and scope statuses; it does not enforce destination capacity. Actual mailbox limits, compatibility with restricted storage, and merging are not inferred. Players still check and send by hand.
