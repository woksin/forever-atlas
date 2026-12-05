# ADR 0147: Sell-through adjusted value for one listing attempt

## Status

Accepted. Not built, tested or run; generated Arc proxies and live behavior are unverified.

## Context

Workshop's margin at the auction reference does not account for failed listings. The Sell advisor's proceeds scenario subtracts the entered deposit loss from the after-cut proceeds but does not weight either by outcomes. Neither figure is realized profit. [ADR 0142](0142-sell-through.md) and [ADR 0146](0146-price-band-sell-through.md) provide workspace item and price-band outcomes from imported evidence.

## Decision

Show a separate estimate alongside the existing figures. For one listing with proposed gross buyout `gross`, the net sale proceeds are `floor(gross × (1 − auction-house cut))`. Under Classic rules a sale returns the deposit; expiry or cancellation loses it. Use the existing per-listing deposit loss recorded in Sell preferences for the market; do not subtract it on success.

```text
value per listing attempt = P(sold) × net sale proceeds − (1 − P(sold)) × deposit loss
```

When deposit loss is unknown, omit that term and label the omission. A recorded zero is known. Without a usable quote and a recorded cut, no estimate is shown. The result is estimated auction recovery, not profit after materials or acquisition costs; it excludes the item's retained value when unsold, relists, and vendor fallback.

- Use the same 30-day workspace outcome selection as ADR 0142. Relative to the current lowest ask, classify the proposed **unit** buyout using ADR 0146's bands (at most 90%, over 90% through 110%, over 110%). Use `sold / outcomes` in that band if it has at least **10** outcomes. Otherwise use the item overall if it has at least **10** outcomes. With neither source, show “Not enough outcomes” and the item sample, never a default probability. Both cancellations and expiries count as non-sales.
- **Workshop → Craft or buy:** the new column models one listing of one craft's known output at the observed unit reference in the selected listing market. Only a real quote no more than 24 hours old is used. This selector does not change the market used by the existing comparison. Known non-tradeable outputs are excluded. Output cost, original margins and cooldown ranking are unchanged.
- **Market → Sell advisor:** the new column models one listing of a stack with real `Post` advice, at its existing proposed price and in the character's market. Existing proceeds, advice, exports and default ordering are unchanged.
- Both columns identify the estimate's source (price band or item overall) and sample size, in English and Norwegian Bokmål. Selecting the column header opts into descending order, with unknown values last; selecting it again restores the original order.

## Consequences

This is a read-only estimate; no event or replay contract changes. Both screens reuse the outcome and price-band computations. Histories are loaded only for quoted item IDs that can meet the sample floor, not for the whole market. Sample and fixture evidence never substitutes for real outcomes or quotes.

Observed rates are not guaranteed sale probabilities. They pool eligible workspace outcomes, do not model stack size or listing duration, and inherit the source and matching biases of ADRs 0142 and 0146. Estimates refresh with their screen's computed query, not a separate live feed. The production plan preview, Market Deals and other ranking or export consumers do not use this value. No game action is taken.
