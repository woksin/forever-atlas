# ADR 0310: Chart observed gold without reconstructing balances

Status: Accepted, unverified (B-513).

## Decision

Show a liquid-coin history in Ledger (account and character choices) and on character detail. Derive the history from existing `CharacterObserved` and `CurrencyObserved` facts, not from item prices, waiting mail, open auctions or the ledger. Keep a new replayable log because the prior goal history only keeps one valued reading per day. Display at most 90 dated observations per character within the latest 90 UTC days. Reimports of the same instant do not add points; prefer valued and then more complete evidence, and keep a reported zero distinct from a missing balance. Exclude future and undated readings. Keep the existing Chronicle query behind the old gold-goal history unchanged.

Scope account series by workspace, account alias, region, ruleset and demo status, using the currently active roster. Linked streams contribute evidence to the kept character, not a second character. At each UTC day with observations use each member's last reading of that day. Publish a sum only when every member has a balance, and mark it partial if any contributing reading is partial. The chart explicitly calls out that observations on the same day are not necessarily simultaneous. It does not carry forward old values, and changing the active roster can change historical account coverage.

Mark incomplete coverage and breaks longer than the existing seven-day character freshness baseline. Annotate UTC days with counts of imports (actual receipt time) and counted character-attributed ledger movements (occurrence time, with signed net copper). These annotations explain context, not a cause or adjustment of any balance. Unassigned, duplicate, voided, pending and internal-transfer cash lines do not add to the marks. Keep demo points and sample movements identified and isolated from actual histories.

Observations and sums are integer copper. Send exact decimal digits rather than JSON numbers at the API boundary so the accessible table and summary retain large amounts in JavaScript. The chart is paired with a B-455 summary and keyboard-toggleable table of balances, gaps and annotations. No new events, backup fields or addon changes are needed; a workspace restored from backup can show only the coin observations actually restored by the existing format.

## Verification

Chronicle replay of existing workspaces, Arc proxy generation, demo and live query updates, and the chart at 320 px and 400% zoom remain unverified.
