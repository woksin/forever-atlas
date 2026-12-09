# ADR 0228: Show the evidence behind crafting and market prices

**Status:** Accepted
**Backlog:** B-446, B-454

## Decision

- Workshop lets the player find a recipe by recipe or output name. The Workshop details and the Market item page answer who can craft it from the selected workspace's active characters, using the observed recipe catalog, profession matrix and cooldown records. Synthetic recipes are only offered in demo workspaces.
- A recipe observed on a character is positive evidence. No recipe-window evidence is “not read yet”; a partial book that did not show the recipe is “not seen”, not proof that the character does not know it. A dated complete profession list can establish that the profession is absent. Skill and cooldown evidence are independent; a missing timer does not imply a cooldown is ready.
- Reagent rows reuse the Stock evidence behind claims and **Where is it?**. Mail hints identify observed unbound bags/bank stock on an eligible same-realm alt, not guaranteed free stock. They neither allocate a claimed unit nor send anything; the player can open existing Mail routing to plan the transfer.
- A market-derived band or typical price needs **at least 3 priced scans on 3 distinct UTC dates**. This is a constant, not a new workspace setting. Depth is the number of priced scans in the figure's existing evidence window and the inclusive UTC date span from first to last scan. For example, seven priced scans between Monday and Wednesday show “7 scans over 3 days”; a burst on Monday alone stays “Warming up”. Dated aggregate buckets contribute their stored priced-scan counts, not one scan per bucket.
- Keep individual observed asks visible when history is thin. Withhold typical prices, bands and forecasts; their existing freshness, sample and eligibility rules still apply. For below-typical deals, the current ask does not count toward its own historical comparison. Historical listing bands use evidence available at listing time; their depth label is the shallowest included observation window (by scan count, then span).

## Consequences

Both features reuse existing evidence and add no events, migrations, MCP tools or catalog version change. Absence from a partial recipe book remains uncertain until there is better evidence. Markets warm independently and may have a usable observed ask before they have a typical price or a band.
