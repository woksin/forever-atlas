# Live listing caps

The relist worklist and Sell walk-through share a browser-local cap per workspace and item. Clear the number to unset it; zero means hold back all further posts. Each active view owns the cap state and reloads it on mount, so a cap set in one Market tab appears in the other.

The count comes from Monitoring’s live own-auctions query, not the ranked relist rows or the filtered Sell rows. Each observed listing counts once, including listings from other characters in the workspace. At or above the cap, another listing would exceed it. A missing query result is unknown, not zero. The cap only changes advice; it does not post, cancel, or track unobserved actions in game.
