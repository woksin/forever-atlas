# ADR 0332: Watchlist groups and suggestions

**Status:** Implemented, unverified (B-520).

## Decision

Market → Watchlist names groups in the workspace and stores group memberships and free-form tags on the existing market-scoped watch entries. There are up to 32 uniquely named groups (48 characters), with up to eight groups and eight distinct tags (32 characters each) per item. Names and tags are trimmed; uniqueness is case-insensitive. Stable group IDs allow renaming without changing memberships. A deleted group is hidden without unwatching its items or removing their tags. Undo can restore that group and still-retained memberships; only active memberships are exported.

Suggestions combine wanted items and restock targets for active characters in the selected market with outstanding reagent inputs from saved plans for that market. The same item can have several reasons. A suggestion never writes on its own: clicking Add to group confirms exactly one item and preserves its other active memberships, alert thresholds and tags. Undo removes the watch only when confirmation created it and it has not acquired an alert band.

A group shows the range of the latest observed unit asks across member items, separated by provider, evidence kind and fixture status. The number of priced items and oldest/newest contributing observation ages explain the range. Missing asks do not become prices, and price bounds travel as decimal copper strings for exact display. Held counts use observed bags and banks of active characters for the market; partial positive totals are lower bounds, and lack of evidence is not a zero.

`watchlist-group-changed` and `watchlist-item-organized` carry workspace ownership and participate in Recent changes, undo and erasure. Backups optionally carry the active group list and organization on watched entries, not computed suggestions or market evidence. Old backups remain valid. As with other additive sections, merge leaves existing entries alone; it refuses an import that would leave missing group references or duplicate group names.
