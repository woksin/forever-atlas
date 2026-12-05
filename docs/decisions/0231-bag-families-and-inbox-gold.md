# ADR 0231: Bag families and gold waiting in mail (B-448, B-449)

**Status:** implemented; build, proxy generation, tests and live-client verification not run.

## Bag families

Record the optional unsigned family mask returned with free slots by the guarded container API. The backpack and main bank are intrinsically general-purpose when no mask is reported; the keyring is always separate. Subclass is used only as the legacy fallback for events recorded before `BagFamily` existed: on rows without a mask, subclass zero means general-purpose and a positive subclass means specialty without identifying a family mask. An equipped bag with neither a mask nor a subclass stays unknown. Storage lists family totals and free slots (including unknown family and unrecognized masks); restock distinguishes general-purpose and observed specialty space. Routing and low-space advice use only general-purpose slots. If coverage is incomplete or an unclassified bag might contribute free slots, general-purpose advice stays unknown. A free-only adapter reading cannot supply family or total capacity.

## Inbox money

Read attached copper from the guarded inbox header and record it separately from COD. Keep an optional coverage flag; a complete zero is different from a missing, old-client or unreadable reading. Partial positive readings are lower bounds. Character detail and the login route show the last observation with its age and available expiry, not a live balance. A newer complete empty/no-money reading clears the signal; it does not prove collection vs. deletion, expiry or return. Only an independently imported purse reading can add collected copper to net worth and goal progress. Do not create an income entry, infer a transfer, or add inbox values to auction/coin-movement calculations. Inbox indexes are snapshot positions and never merge as mail identities.

Both signals use optional fields in existing v1 observations and events. Character-stream snapshots preserve their own dates/provenance through workspace export, restore, merge and deletion. Container IDs must be unique and in scope; existing row/byte/duplicate-import limits still apply. B-007 must confirm the API shape, specialized masks, money/COD header positions and mailbox refresh timing on Forever.
