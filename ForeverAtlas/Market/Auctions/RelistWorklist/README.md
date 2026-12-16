# Relist worklist

`RelistWorklistInWorkspace` uses Monitoring’s live listing/ask join, then ranks review candidates and attaches matching sell-through bands from the existing workspace outcome and price-band readers. The shared join includes passed end times for this slice only. A retained listing with a passed end time is not an imported outcome; disappeared listings cannot be identified as unsold.

`RelistWorklistPanel` renders the server-ranked rows in Market → My auctions. Market supplies the workspace and the item names shared with the active-listings table; the row reuses the evidence components from Auctions. It also binds the [browser-local listing cap](../../ListingCaps/README.md) for each item. The cap is advisory and does not change the server's ranking, freshness rules or review thresholds. See [ADR 0163](../../../../docs/decisions/0163-a-own-auction-relist-worklist.md).
