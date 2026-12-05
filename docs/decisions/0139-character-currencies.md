# ADR 0139 — Character currencies

## Context

Syndicator and BagSync record non-copper balances, but their legacy import payload shares the gold snapshot. The Forever Atlas addon can also observe a visible currency list at a different time than it reads gold. Treating those observations as interchangeable loses provenance and can turn gaps into apparent zeros.

## Decision

- Record `CurrencyBalancesObserved` on the existing character stream and keep its latest snapshot on `CharacterDetail`, separate from gold. Keep observed IDs, quantities and the source; dates, names and maximums are optional. Older events with currency rows on `CurrencyObserved` can supply legacy evidence; Inventory keeps reading the legacy shape.
- Apply the same provenance merge as inventory containers: prefer dated evidence, and refresh undated evidence only from the same known source. A partial snapshot only describes its listed rows. Do not merge two sources' balances for one character, infer a missing zero, or guess a currency ID, translation, maximum or time.
- Show character balances and sums of observed balances by account alias, region, ruleset and currency ID. Keep demo and real rows separate. An unknown account cannot be included in a named account total. Show how many characters contributed and the oldest dated evidence, with undated contributions marked separately. These are past observations, not live balances.
- Use the optional v1 `currencyBalances` section in workspace snapshots, preserving the time and original source. The ordinary source is taken from the import, not from a claim in its section. Workspace deletion uses the existing character removal event.

## Verification limits

The layouts were established from the pinned Syndicator and BagSync sources, not real Forever files. The addon probes currency-list readers, keeps only visible identified rows, does not expand headers, and makes no collection without supported readers. The Classic/Forever API variants and optional fields are unverified in a live client.
