# Relist worklist

`RelistWorklistInWorkspace` uses Monitoring’s live listing/ask join, then ranks review candidates and attaches matching sell-through bands from the existing workspace outcome and price-band readers. The shared join includes passed end times for this slice only. A retained listing with a passed end time is not an imported outcome; disappeared listings cannot be identified as unsold.

`RelistWorklistPanel` renders the server-ranked rows in Market → My auctions. It owns no stored state, edits or actions. Market supplies the workspace and the item names shared with the active-listings table; the row reuses the evidence components from Auctions. Keep rank, freshness and review thresholds on the server. See [ADR 0163](../../../../docs/decisions/0163-a-own-auction-relist-worklist.md).
