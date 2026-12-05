# 0282 — One coverage reason lookup for empty states and capture gaps

**Status:** Implemented, unverified (not built, linted or run). Covers [B-345](../product/BACKLOG.md), [B-393](../product/BACKLOG.md) and the chip icons of [B-384](../product/BACKLOG.md).

## Decision

Each screen used to choose its own empty-state reason and action. `Design/coverageReasons.ts` is now the one lookup, keyed by data section (`DataSection`: an addon coverage section such as `bank` or `professions`, or a screen area such as `inventory` or `collections`) and, optionally, character.

- **Reasons.** `noImport`, `neverCaptured`, `stale`, `addonSectionMissing`, `sourceDisabled`, `demoMode` and `filtered`. `reasonFor(facts, section, characterId?)` derives one from workspace facts and the Data coverage cells, in this order: demo, nothing imported, source disabled, addon section missing, never captured, stale. A fresh capture, or no basis for a reason, returns no reason; unknown stays unknown.
- **Fix action.** `fixFor(reason, section?)` returns one action: the import page (`noImport`, `demoMode`), the onboarding preset step that captures the section (`neverCaptured`, from `presetStepPaths`), the data-quality inbox (`stale`), Data coverage (`addonSectionMissing`, and `neverCaptured` for a section without a preset step), settings (`sourceDisabled`) or clearing the filter (`filtered`, done by the screen).
- **Wiring.** `EmptyState` and `QueryState` take the section (`section`, `emptySection`) and take their default action from the lookup. The screen-level `EmptyReason` maps to a coverage reason through `coverageReasonOf`; `stale` and `addonMissing` are new screen-level reasons with their own text. A custom `action` still wins. Existing screen messages are unchanged. Screens migrated: Today, Agenda, Characters, Inventory, Market, Workshop, Farming, Ledger, Progression, Recap and the Collections lists.
- **Behaviour change.** An addon-fed list that was empty because the addon had not reported a section used to link to Data coverage; where the section has a preset step it now links to that step with the label "Set up this data" ("Sett opp disse dataene"). Where it has none it still opens Data coverage.
- **Chip icons (B-384).** The device preference that adds an icon to chips now also applies to the fixture, alert, alert-status, source health, source enabled, undercut and own-listing demo chips, through `useStateIcon`. Chips keep stating the state in words.

Text is in English and Norwegian Bokmål (`nb`, the default) in `designText`. No new events, commands or proxies.

## Consequences

- A new reason or fix is added in one place. `reasonFor` is pure and can be specified without rendering; no spec was added because the project has no frontend spec runner.
- Screens still pass their reason from local state; none yet calls `reasonFor` with live coverage facts, because no hook assembles `CoverageFacts` for a workspace. The per-character capture steps of B-393 stay in `Settings/Coverage/coverage.ts` (`captureStep`) and are not merged into the lookup.
- Chips beyond those named above, most of the roughly 190 `Chip` uses, still carry no icon.
