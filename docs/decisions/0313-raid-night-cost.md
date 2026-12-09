# ADR 0313: Compare known raid-night costs and loot

Status: Accepted, unverified (B-510).

## Decision

Progression → Recaps → Raid night cost derives up to 20 recent character nights from B-419's dated own-character raid entries. A night is the raid entry's calendar date in the browser's time zone. Lockouts alone do not establish a night. Multiple raid entries on the same character and date share a card. The query uses active, non-demo characters in the selected workspace without folding linked characters together.

- **Consumables.** Count B-426 own uses from non-partial log imports whose raid name and segment start date match an entry that night. Deduplicate identical character/item/time observations from overlapping files. Where the character's region, ruleset and faction identify a market, multiply the observed quantity by the range of available positive ask and reference prices on a workspace-aware quote no older than 24 hours. This is a current replacement estimate, not expenditure at the time or a guarantee of available stock. With one price, show that estimate alone. No fixtures or cross-market fallback.
- **Repairs.** Show non-voided repair expenses explicitly recorded for the character on the same date. A ledger repair is not linked to the raid itself. The latest B-408 quote, if seen that night after the first raid entry, is shown separately as an unverified quote, never payment. The quote is unknown for characters with a routed alias because the latest quote does not carry an entry identifier.
- **GDKP.** Use only non-voided B-420 payments with the same character, entered raid date and matching raid name. The entered date is used as recorded, without converting its ledger midnight to the browser time zone. No workspace-wide payments or payouts are assumed to belong to a character or counted as loot.
- **Loot.** Match own instance recaps to the raid entry by record ID and entry instant. Show observed loot coin and estimate the observed items at their workspace's observed NPC sell prices. This is not a sale or an auction valuation and says nothing about tradeability. The backlog cites B-113 for loot value, but B-113 is global search; no loot read contract is taken from it.

All arithmetic uses integer-copper endpoints kept within the exact JavaScript integer range. Missing costs or values remain unknown, including missing item prices; the known cost range less the known loot range is shown only when there is some usable evidence on both sides. It is explicitly partial, not a net profit statement. Prices carry source and observation time; fixture prices are never used.

## Consequences

This is a read-only Arc query over the existing Chronicle models, refreshed on evidence changes and periodically for prices. There are no new events, backup settings, addon changes or demo amounts. Calendar dates and name matching are conservative proxies, not a shared raid-session identifier; incomplete log, recap, repair and ledger coverage is expected. A midnight-spanning segment or recap stays with its entry date, but a repair payment on the next calendar date isn't inferred to belong to it. Compile, Arc binding, live data updates, browser behavior and Forever capture coverage are unverified.
