# ADR 0175: Estimate restock consumption from observed depletion

Status: Accepted (B-372)

## Context

Players set restock targets themselves (ADR 0125), including targets copied from raid prep (ADR 0167). A character's own observed stock history can help size a target. Bags alone cannot distinguish use from depositing an item in the bank, and disappearance from bags plus bank still does not prove use.

## Decision

- Read existing import events into a bounded character history. An endpoint is the sum of complete, dated bags and bank from the same import and source, captured within five minutes of one another. A missing item in that complete pair counts as zero; missing, partial or undated sections do not count. Keep the latest pair per UTC day and source, up to 32 pairs per character. Keep up to 64 dated sightings of items in mail or owned auctions as movement evidence. Order by observation time, not arrival time.
- On read, use the most recently observed eligible source for that character and at most 90 days of history. Compare consecutive selected endpoints at least one day apart; gaps over 30 days establish a new baseline rather than a sample. Sample a net decrease only, normalized to units per week. Flat intervals and increases do not contribute rates. Exclude and count changed intervals with matching movement evidence: dated inbox/auction sightings, outgoing mail, identified auction invoices, returns or Journalator auction entries, or manual trades for that item in the workspace. Manual trades have no character attribution, so err on the side of excluding a possibly affected interval.
- Show the minimum and maximum observed weekly rates and sample count at three or more eligible decreases. This is an observed range, not a confidence interval or a calendar-week average. Below three, show the sample count and “Not enough samples”, not a guessed rate. Divide the target by the high and low rates to give the corresponding days of cover. Show days of cover next to the shortfall for observed stock only if its bags and bank are fresh, complete and comparable to the history. This does not change the shortfall, shopping quantity or reminder behavior.
- Use the existing active-character filter. Archived or linked-away characters do not appear, and their past observations are not folded into another character. No new events, portable history format, item lists, or in-game actions. History is replayable from existing facts and removed with the workspace.

## Consequences

Several comparable imports are necessary; for the native addon, an old bank scan paired with more recent bags will not qualify. Imports that carry no section timestamps or no history may show no samples. Known movement can exclude genuine use, and unobserved or unidentified movement can still resemble consumption. Net depletion also misses use masked by replenishment. Estimates describe the observed decreases, not what will happen while the character is idle.
