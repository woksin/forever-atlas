# Handoff prompt — Market Reset & Opportunity Intelligence

Give this instruction to the coding agent in the existing Forever Atlas repository:

> Implement the Market Reset & Opportunity Intelligence feature described in `MARKET_RESET_INTELLIGENCE.md` as an extension of the existing Forever Atlas master specification and roadmap. Read the document in full, inspect `market-reset-design.html` and the deterministic `market-reset-fixtures.json`, and read the repository's AGENTS.md and installed official Cratis application AI profiles. Use the actual existing Cratis Arc, Chronicle, SQLite and React/Cratis Components/MUI implementation, rather than creating a separate app. Start with the working scenario-lab vertical slice M1, build/test it, then progress through M2–M6. Reuse the existing account/market/catalog/ledger/crafting/provider architecture. Ensure every financial calculation is server-side, verified by tests and traceable to evidence. Make the feature reusable by any player and market. Do not automate game transactions, fabricate market data, or store third-party data beyond permitted rights. Update roadmap, status, decisions, model/specifications and tests as each slice ships. Work in small reviewable commits, and continue implementation rather than stopping with a plan. If data sources or credentials are blocked, deliver the functioning fixture-backed slice and explicitly report the integration blocker. The design HTML is illustrative, not production code. Do not copy its local arithmetic into the React application. Follow the original project release process for the addon.

## Contents

- `MARKET_RESET_INTELLIGENCE.md` — complete behavior, algorithms, architecture, integration contracts, UX, test matrix, sources and staged delivery instructions.
- `market-reset-fixtures.json` — synthetic numerical test vectors in integer copper with exact-decimal analytic fee assumptions.
- `market-reset-design.html` — self-contained responsive UX reference with interactive scenario controls and sample strategy filters; open in any modern browser. No live data or network requests.

Copy these files to an appropriate repository feature-spec directory, such as `docs/features/market-opportunities/`, and link from the master roadmap. Do not replace the original master specification. The feature uses the master spec's existing design tokens, provider permissions and policy boundaries.
