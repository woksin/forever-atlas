# What-if sandbox

`SandboxBaselineForWorkspace` composes existing workspace evidence. The Goals tab holds two drafts in browser storage, keyed by workspace and scenario. It reads current-market liquidation contributors through the existing valuation query. Drafts contain knob values and selected item IDs only, not projections or saved prices.

`simulate` compares each goal independently. No allocation override means the existing gold ledger pace is used; an explicit mix replaces it with the weighted observed activity yields. A sale and purchase adjust the gold amount once, not the repeating rate. The scenario never changes the original goal or performs actions for the player.
