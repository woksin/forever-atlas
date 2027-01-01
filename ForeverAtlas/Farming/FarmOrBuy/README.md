# Farm or buy

Compare the average time to farm an item with what it costs to buy. The optional income gives the time to earn the gold and the break-even price. The verdict treats rates within 5% as about the same.

`farmOrBuyInput.ts` reads only the active rate or chance fields and reuses the palette's money parser. `farmOrBuy.ts` keeps the estimates unrounded, with the 50% and 90% milestones for the first drop (assuming independent tries with the same chance). The example is made up.

The calculator works without a workspace. It keeps the draft only while the page is open and makes no requests or saves.
