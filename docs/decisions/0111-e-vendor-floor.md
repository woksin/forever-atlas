# 0111 — Vendor floor is a separate price basis

**Status:** Implemented; build and runtime verification pending.

`IVendorPriceLookup.GetQuotes(workspaceId, itemIds)` reads the latest workspace-scoped observations from the [item catalog](0108-e-observed-item-catalog.md). A quote carries NPC sell copper per unit, the source, and the item row's observation time. Missing prices are omitted; an observed zero is not replaced or treated as proof that an item can be sold. A newer catalog row with no sell price makes the floor unknown. There is no auction market key or inferred price and no change to `IItemPriceLookup`.

Market Sources and market item detail show observed floors separately from auctions. Workshop values recipe outputs and disposal options without assuming an auction route for known nontradeable outputs. The production-plan floor is live and not included in the saved plan fingerprint or inputs. For the Workshop screen, fixture vendor floors are used only in demo workspaces and carry the synthetic catalog version, without an observation time. Today's legacy Workshop comparison remains synthetic. Reagent costing and the synthetic recipe catalog are unchanged.

Farming and Ledger keep the observed minimum for recorded unsold loot separate from realized sales and other estimates. The minimum uses only usable prices, counts excluded lines, and shows the oldest observation included. It is not a claim that the items are still in bags or that a vendor will buy them. Sample sessions are excluded. No new events or migrations are needed.
