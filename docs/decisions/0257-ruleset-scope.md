# 0257 — Ruleset scope for characters and prices

Status: Implemented, unverified (B-443). Product decision: [ADR 0250](0250-product-owner-decisions-batch.md).

## Scope

A character has one scope: its observed realm, when known, and its ruleset. A workspace can hold characters on different rulesets without pooling their prices. `MarketKey` remains `region/ruleset/house`; adding realm is deferred until the B-326 probe shows more than one realm per ruleset. If it does, migrate the market keys in a separate task. Ledger and gold-goal ruleset filters are also follow-up work.

## Detection and assignment

The Atlas addon reports `Hardcore` only when `C_GameRules.IsHardcoreActive()` returns true. Otherwise it reports `Unknown`; it does not infer a ruleset from the realm name. The existing AltsForever adapter's exact ruleset-code match on the realm text when its `rulesets` entry is missing is unchanged.

After a first import, choose the ruleset for any character whose game did not report it. The choice is recorded once on that character as `character-context-set`. Existing unscoped characters are flagged in Market and can be assigned in **Settings → Character mapping**. There is no automatic or bulk assignment. A context assignment fills only an unknown region or ruleset. The first known ruleset sticks; a later conflicting observation is shown on Character detail and does not move a character or its prices to another ruleset. Atlas does not offer re-scoping after a transfer.

## Identity and workspace merge

Identity suggestions and newly confirmed links require equal rulesets and exclude differing known realms. `Unknown` matches only `Unknown` for those new links. When restoring a link during workspace import or merge, a ruleset mismatch makes it not applicable only when both rulesets are known. An unknown ruleset does not block restoration, so older backups retain their links. A workspace merge blocks its Characters section when matching account aliases and source character keys have different rulesets or different known realms. The workspace snapshot reader does not export the live client build, so a merge reads the live realm from `CharacterDetail` when the incoming file has realm evidence. This does not change what backups contain. Existing confirmed links are not rewritten. No event types or export fields are added.

## Market imports

Auctionator and Forever saved-price imports accept the five Forever ruleset codes only: `PvE`, `PvP`, `RP`, `RP-PvP`, and `Hardcore`. Imports still accept other casing of these same codes, as their keys are already case-insensitive. Auctioneer Classic Era retains its existing free-text `Classic Era <realm>` scope and validation, so its prices stay separate from Forever. Earlier free-text markets keep their stored keys and labels; for example, `normal` is not merged into `pve`. The fixture market is unchanged.

## Verification outstanding

Verify the generated Arc proxy, projections and replay, merge refusal, and the import and mapping flows in integration. B-007 and B-326 must verify the client signals and realm topology on a real client.
