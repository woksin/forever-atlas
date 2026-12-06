# ADR 0309: Resolve pasted items against the observed workspace catalog

Status: Implemented, unverified (B-512).

## Decision

Wanted items, personal and template restock targets, and the market screener's Watchlist view use one item input. It sends bounded text to the Arc query `ResolvePastedItem`. An item link or `item:` string supplies only its positive base item ID; variants and bracketed captions do not supply a name or other facts. A bare ID follows the same lookup. Exact names are compared ordinally, ignoring case and outer whitespace. A name shared by distinct IDs stays ambiguous and asks for an ID or link. Unknown IDs are shown as extracted but unresolved, even if a link caption looks like a known name. Only observations from the current workspace's item catalog can resolve a paste; there is no market lookup, fuzzy lookup or cross-workspace fallback.

The form retains its text and displays the input kind and catalog result before accepting a write. The generated proxy uses a QUERY body so pasted text is not in the app's request URL. The response identifies the workspace and term so an older answer cannot replace a new input. The raw paste and its result are not saved. Restock pickers can still select an explicitly offered observed item, and existing saved targets remain editable without re-proving the item. The Watchlist add form uses the current market and only pairs demo workspaces with the fixture market.

No new events, persisted read models or workspace data formats are introduced. Confirming the item uses the existing wanted, personal or template restock, or watchlist command; existing validation and storage rules still apply.

## Verification still due

Generate the proxy, build and verify request handling through the local-session boundary. In the UI, check all four formats, case and whitespace, duplicate names, unknown IDs with known link captions, malformed or multi-item pastes, and rapid input or workspace changes. Verify unsupported and unresolved text is retained without enabling a write. Check canonical link syntax with a live Forever client; there is no addon change.
