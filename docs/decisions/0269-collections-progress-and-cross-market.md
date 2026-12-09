# 0269 — Collection progress and cross-market context

Status: Implemented; runtime verification outstanding (B-209, B-101).

## Collections

Guide counts observations by character. Mount journal IDs, learned companion spell IDs, title IDs and toy item IDs are separate domains. The addon captures positive companion, title and toy IDs only when the corresponding client APIs are available and the active character matches. A bounded, partial snapshot (up to 512 distinct IDs per section) establishes what was observed, not what the character lacks. Toy observations are displayed only if present. The existing pinned AllTheThings account and character cache tables remain separate; their labels describe cache scope, not game ownership. The known recipe union covers active alts in the workspace, not account-wide recipe learning.

The missing view is the complement of positive observations **within the applicable catalog only**. Currently only the demo has catalog coverage: matched fixture mount/companion IDs and exalted fixture factions. Neither ATT nor unmatched live IDs supply a denominator. Rarity comes from observed item quality (rare, epic or legendary) joined to the character's own loot receipts, not drop chance, a world loot window or bag ownership. Quick leads are the three closest measured Revered standings within 3,000 points of Exalted and up to three low-price, copper-only recipe vendor sightings for the character. Vendor item IDs are not recipe spell IDs, so a sighting is not proof of an unlearned recipe, current stock or eligibility.

`character-collections-observed` uses the existing character stream. The three optional sections pass through SavedVariables or portable account import; each retains the newest dated positive snapshot independently. Workspace export/import and merge use those same sections, including their observation times in merge comparison. Optional null sections are omitted, so older backups still represent absence of evidence. The event inherits character-stream deletion and the `CharacterDetail` removal reducer. Manual collection goals and planner effects do not change.

## Markets

Market item detail reads workspace-owned scan history, never another workspace's shared price rows. Demo workspaces may show only the existing synthetic Alliance/Horde series. A comparison requires two distinct market keys with permitted evidence for the item. A row takes one source's warmed, dated rolling ask reference and shows observation freshness, source, and applicable rights. Insufficient or inferred history may still describe evidence, but cannot supply a reference. No new provider grants, export, MCP surfaces or market events are introduced.

[ADR 0257](0257-ruleset-scope.md) still governs `region/ruleset/house`; no realm is inferred or added, no canonical keys are rewritten, and no reference combines markets. A neutral ↔ faction hint is a positive per-unit spread after the recorded **destination** cut, using the existing cut calculation and the workspace's maximum age. It requires two eligible, warmed references from the same known region/ruleset. Deposit evidence is shown separately (loss and transfer costs are excluded). Other rulesets may be compared but never generate a transfer hint. There is no direct faction ↔ faction trade claim, fixture hint, or assumption of stock, house access, sale or realm/character transfer feasibility.

## Verification outstanding

Verify the client API probes and IDs against consented Forever samples. Runtime checks should cover collection export/restore/merge/deletion, Arc proxy generation, two live market keys including a dated neutral scan, and suppressed hints for inferred, stale, wrong-scope or fee-less evidence. There is still no verified live ownership mapping or licensed live collectible catalog.
