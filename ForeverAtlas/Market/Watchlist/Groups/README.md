# Watchlist groups panel

The Watchlist view owns the panel's workspace/market key. The panel owns the active group, selected item and pending commands; the item form keeps its draft until the watched entry changes. `GroupOverview` and `GroupSuggestions` are live, read-only views. Only an explicit item save or suggestion button writes a classification; the suggestion command adds one membership without replacing the existing tags or memberships.
