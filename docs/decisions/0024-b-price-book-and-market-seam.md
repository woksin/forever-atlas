# ADR 0024: One price book; auction prices arrive through `IItemPriceLookup` or stay unknown

**Status:** Accepted for M3.

## Context

Track B needs prices; the market track owns auction data and is built in parallel. Spec §12.1 separates cash spent from the value of stock already owned.

## Decision

`Economy/Pricing/IItemPriceLookup` is the seam. Track B registers no implementation, so `PriceBook` sees no quotes, reports `HasMarketPrices = false`, and the screens say auction prices are unknown. The price book answers three different questions and names the basis of each answer: the cheapest way to buy one more unit (vendor or auction ask), the economic cost of using a unit (falling back to the vendor sale value of owned stock, so owned materials are never free), and what a unit could return (auction reference, else vendor sale value). A price that is not known is null and propagates: a craft cost with one unpriced reagent is unknown.

## Consequences

The market track can register a lookup without touching track B code. Auction fees, deposit and sale probability are not modelled; margins are gross and labelled as estimates. Market depth is only respected as the listed quantity of one quote; the remainder is reported as unpriced.
