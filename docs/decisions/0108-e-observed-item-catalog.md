# 0108 — Workspace-scoped observed item information

**Status:** Accepted; live-client and import verification pending.

The addon records client-localized base item information only for IDs it already exports. It keeps a bounded cache rather than scanning item IDs or claiming completeness. The account export's optional item section has its own version and timestamp per row. One workspace may import it from multiple device or account exports; a newer name can therefore come from a client with a different locale.

Chronicle keys item streams by workspace and item ID. The protected workspace import decision tracks the last accepted timestamp per item, so competing imports and deletion share the existing workspace guard. Equal timestamps keep the first observation. A later observation replaces the whole row rather than carrying forward fields the latest client could not read. Omission from an export is not deletion. Workspace deletion removes the catalog read rows; historical events follow the same retention limits as other workspace imports. The canonical workspace snapshot exporter does not reconstruct the catalog; retain the addon export if it is needed for recovery.

Vendor sell copper is optional observation metadata. `IItemPriceLookup` works by market key and returns an ask and a reference value, neither of which represents a workspace's observed NPC buy price. A future vendor floor should be a separately labelled price kind and not a fallback market quote.
