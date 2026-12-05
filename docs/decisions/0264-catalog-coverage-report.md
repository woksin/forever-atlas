# ADR 0264: Catalog coverage report

**Status:** Accepted for B-216. B-201 currently provides the versioned synthetic progression graph, not a verified Forever catalog.

## Decision

Settings → Catalog coverage report reads a point-in-time snapshot from local Chronicle read models and built-in catalogs. It uses the Settings diagnostics request boundary and checks the requested workspace exists and is not deleted. Refresh recomputes the report; nothing is fetched, written or retained. No events, migrations, tools or MCP catalog changes.

| Catalog examined | Counting and comparison |
| --- | --- |
| Progression fixture | Count items, quests, factions, activities and other reference rows (sources, weights, stats, prep, attunements, training and reputation). Only demo imports match demo item, quest and faction entries. Raid plans can explicitly reference fixture activities even in a real workspace. |
| Professions and Workshop | Count synthetic items and recipes; join saved plan input and output IDs against the Workshop catalog. Report Classic Era secondary rank rules as unverified. Count observed recipes by profession and recipe key; client recipe IDs and synthetic Workshop IDs are not interchangeable. |
| Imported item catalog | Compare item metadata IDs with current bag, bank, mail, equipment, auction and learned-recipe item references from active characters. Observation does not verify game mechanics. |
| Content | Count fixture impact subjects and links separately from stored timeline facts. Only plan-driving facts (`Confirmed`, `Rescheduled`) with non-fixture evidence explicitly scoped to `Forever` or `WoW Forever` count as verified. Reviewed facts without that scope are Forever-unknown. Fixtures and facts without current approval are unverified. Corrections, audits and the impact lookup wrap existing data and do not supply separate catalog entries. |
| Collections | Count collectible sources and compare selected workspace goals by kind and ID. Do not match mount journal IDs with goal IDs: no mapping is verified. Fixture sources only cover demo goals. |
| Farm routes and market fixture | Count route rows and sample market items. Compare saved session route IDs; do not use synthetic market IDs to check live market data. |
| Glossary, addon metadata and tool catalog | Count glossary terms on the client; game verification, IDs and version freshness do not apply. The addon compatibility table and MCP tool definitions are application metadata, not game catalogs. |

Known version and build labels come from their sources. Fixtures are never current Forever data. For raid and Workshop plans, a saved version that differs from the active catalog version is reported as a mismatch (not necessarily older; version strings are opaque). Unversioned evidence stays unknown. The latest dated numeric client build from the active roster is context, not a claim that other observations were captured on that build. Conflicting builds tied at the latest timestamp are treated as unknown.

## Consequences

Each comparable gap count is a set difference. The API returns exact counts and at most 20 sorted numeric or kind-qualified game IDs per area. Saved activity and route keys are counted without returning their text. The report contains no character/account/workspace identity, player-entered text or evidence URLs. There is no export. “Not checked” means no comparable join is used; zero is not proof of coverage beyond the references checked. Historical imports, non-catalog identifiers and sources without a reliable join remain outside this snapshot.
