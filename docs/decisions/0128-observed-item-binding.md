# ADR 0128: Observe binding per bag and bank stack, and keep unknown apart from unbound

**Status:** Accepted; not built, proxies not regenerated, addon not run. Whether the Forever client reports `isBound` is not verified.

## Context

The mail plan of [ADR 0126](0126-alt-mail-routing-rules.md) could not mark any line as ready to mail, because no inventory source recorded whether an item is bound. The Sell advisor had the same gap: a bound stack cannot be listed on the auction house, and it could still be advised as Post.

Binding belongs to a copy of an item, not to the item id. A bind-on-equip item is tradeable until worn, and a character can hold bound and unbound copies of the same id. The observed item catalog has no bind type, and a bind type would not answer the question anyway.

Newer Classic clients return an `isBound` field from `C_Container.GetContainerItemInfo`. The legacy `GetContainerItemInfo` has no binding return.

## Decision

**Addon.** `Observers/Bags.lua`, which also reads the bank containers for `Observers/Bank.lua`, copies `isBound` into an optional `bound` field on each bag and bank item row. It is copied only when the value is a plain boolean. On the legacy API, or when the field is missing or hidden, the row has no `bound`. The addon never writes `false` for a stack it could not read.

There is no tooltip-scan fallback. Reading `ITEM_SOULBOUND` from a hidden tooltip costs one tooltip per slot on every bag update, across up to 480 slots; it matches localized text; the main bank container needs a different call from the bank bags; and it adds a frame the addon otherwise does not need. A client without `isBound` therefore leaves binding unknown. The fallback can be added later behind the same field without a format change.

**Format.** The root `schema` stays `1`, following the convention for additive optional fields (`suffixFree`, the equipment audit fields). An older companion ignores the field. A section keeps its earlier rows until it is captured again, so one export can mix rows with and without `bound`.

**Import.** `ObservedItem` gains `bool? Bound = null` as its last positional member. The Forever Atlas normalizer reads it for `bags` and `bank`; mail rows and every other source (BagSync, Syndicator, DataStore, Alts Forever) leave it null. `ObservedItem` is also the payload of `InventorySectionObserved` and of the stored bag and bank sections on `CharacterDetail`, so the value reaches the read models with no new event and no new projection. Events recorded before this change deserialize with a null binding.

**Consumers.**

- `Holding` and the Inventory row carry `BoundQuantity` and `UnboundQuantity`; what is in neither is unknown. The holdings table shows them in a Binding column.
- The mail plan splits a matched item by the binding of its stacks: not bound is `Ready` (or `ScopeUnconfirmed`, as before), bound is `Soulbound` and reads "bound – cannot mail", unknown is `BindingUnknown` as before. The amount a rule keeps on the source is taken from bound stacks first, then from stacks of unknown binding, then from unbound ones. An item kept for a gear set stays one line. The enum member keeps the name `Soulbound`; it now means whatever the client calls bound.
- The Sell advisor turns a Post decision for a stack observed as bound into Unknown with a reason. Vendor and Keep decisions are not changed, and binding alone never produces a Vendor decision.

## Consequences

Mail plan lines can be ready to mail, but only for stacks exported by this addon version on a client that reports the field. Everything else reads as before, and the screen says so.

`isBound` is taken as the client gives it. Atlas does not tell soulbound from other kinds of binding, and does not know whether a bound item could still be sent to a character on the same account. A bound line is therefore never routed.

A line with unbound stock in the bank still needs a withdrawal, and binding is as old as the bag or bank observation it came from: an item equipped or bound after the export still reads as not bound until the next capture.

An item held in several binding states gives several lines in the mail plan. `MailPlanLine.KeptOnSource` is the rule's amount on each of them, not the part taken from that line.

A bound stack with no vendor advantage now reads Unknown in the Sell advisor instead of Post. The addon's generated Sell cache is per item id and carries no binding, so a character holding both bound and unbound copies of an item can still see Post advice for the item in game.

The demo fixture has no binding, so demo workspaces show unknown throughout.
