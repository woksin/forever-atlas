# Unnamed items

The Inventory disclosure mounts the worklist only while it is open. The worklist uses the live workspace item catalog to resolve names independently of the evidence queries, so a named item immediately leaves the list. Never use a name from the holdings or farm loot rows: those can include bundled names.

Holdings use the same account revision as Inventory and read all pages in item ID order. The worklist combines live farm session loot (excluding samples) and imported loot award links with the holdings snapshot. An award link represents one distinct character and item pair, not a measured stack. The resulting count ranks evidence; it is not an amount currently owned. Closing the disclosure stops further holdings page requests and unmounts its query consumers.
