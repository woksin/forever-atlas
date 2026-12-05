# ADR 0060: Progression fixture catalog, gear scoring and additive import sections

**Status:** Accepted for M7. Unbuilt and unverified; see [STATUS](../STATUS.md).

## Context

M7 (Progression) needs item, quest, faction, content and training facts plus a way to compare gear. The design ([m7-progression](../design/milestones/m7-progression.md)) requires factual, build-specific, provenance-carrying data and original algorithms, with no guide text and no fixed best-in-slot list. No permitted factual data source has been approved yet. The addon export already carries inventory, equipment, professions and money, but not quest, reputation or attunement state.

## Decision

**Static in-code fixture catalog.** `FixtureCatalog` (`Progression/Catalog`) holds items, acquisition sources, weight sets, quests, attunements, factions, reputation sources, content, prep templates and training entries as in-code records. Every row carries `CatalogProvenance` (source, retrieved-at, game build, license label, `IsFixture`). All rows are synthetic: invented names, `99xxxxx` ids, stats and numbers, not copied from any guide or database. The one exception is item 1234, which the demo account fixture equips. A single `CatalogVersion` (`fixture-2026.1`, build `fixture-0`, `IsFixture = true`) is exposed through `CatalogStatus` with measured coverage and a `NotModeled` list. A versioned catalog store with permitted data replaces it later; read models keep reading through `FixtureCatalog` accessors so that swap is local. Evidence labels (`Fixture`, `Community`, `Observed`, `Manual`, `Unknown`) and `Confidence` keep fixture facts from being presented as game evidence.

**Gear scoring.** Score = sum over the item's stats of `weight × stat value`; a stat with no weight counts as 0. It models nothing else; set bonuses, enchants and gems, talents, caps, weapon skill, conditional effects and simulated output are listed as not modeled with each comparison. A build (`SelectTargetBuild`, per character and role) pins a weight set: a fixture set (`fixture:caster-v1`, `healer-v1`, `melee-v1`, `tank-v1`, labelled "Fixture example, not a recommendation") or a workspace custom set (`SaveCustomStatWeights`, allowlisted stat keys, bounded values, plain-text names). The pinned version is recorded; editing a custom set later is reported and scores use the current version. Upgrade buckets come from the delta against the equipped item's score and the delta as a fraction of the current score: delta ≤ 0 is `NotAnUpgrade`; below 0.05 `Minor`; below 0.15 `Meaningful`; otherwise `Major`; no current score to compare (significance null) with a positive delta is `Major`.

**Unknown stays null.** No weight set, unknown equipment completeness, or an equipped item not in the catalog gives a null score, null delta and `Unknown` bucket with a stated reason. An empty slot counts as score 0 only when equipment was observed complete. Unobserved quest, reputation or attunement state is `Unknown`, never "not done". Observed evidence wins over a manual mark; a disagreement is reported.

**Additive v1 import sections.** The addon export gains three optional sections, `quests`, `reputation` and `attunements`, read by the existing normalizer with the same `completeness` and `observedAt` rules, with no schema bump. `AccountExport` gains nullable `Quests`, `Reputation` and `Attunements` (default null), so older exports and callers are unchanged. Each present section emits one event (`QuestStateObserved`, `ReputationObserved`, `AttunementStateObserved`); an absent section emits none. The demo fixture includes the three sections using synthetic fixture ids.

## Alternatives and consequences

- A database-backed catalog now would need a data source we may not use yet; the fixture keeps the slices runnable and honest but proves nothing about the real game.
- Importing guide-derived best-in-slot lists or routes is excluded by the design principle.
- A bumped schema (v2) would force addon and importer lockstep; optional sections the importer ignores when absent avoid that.
- Weighted-sum scores are transparent but crude; the not-modeled list is part of the result so users do not read them as simulation.
- Fixture data means every progression screen shows fixture-labelled content until the catalog is replaced.
