# Start building Forever Atlas

Copy the entire handoff directory to your work computer. Open a coding agent in a safe parent workspace, with GitHub CLI access for `woksin` if available, then give it the following prompt. The master spec is the full source of requirements and should be kept in the repository, not compressed into a few bullets. The design preview is a local static reference, not a runnable React product.

## Prompt to paste into the coding agent

You are the principal engineer and designer responsible for **Forever Atlas**, a reusable, local-first World of Warcraft Forever companion. Read `FOREVER_ATLAS_MASTER_SPEC.md` in full, inspect `design-preview.html` in a browser, and read `design-tokens.json`. Do not only produce a plan: implement the working application, starting now with the M0–M1 vertical slices and continuing through the roadmap as far as possible with real tests and working functionality. Keep a buildable state and durable progress log.

Create or safely reuse `woksin/forever-atlas` after verifying your GitHub credentials, repo existence and owner. Do not overwrite existing repositories or expose secrets. Begin with the current official Cratis application scaffold, C# + React + TypeScript + SQLite-backed Chronicle. Inspect the CLI and authoritative Cratis AI manifest, install the proper application and documentation profiles, plus supported Screenplay guidance where available; obey the installed rules and keep managed AI instructions intact. Use Arc generated proxies and Cratis Components with the documented MUI renderer adapter. Follow the visual design reference, implement actual proxy-backed screens, not a generic CRUD dashboard.

The app must work for arbitrary players, accounts, devices, regions, rulesets and factions, and must not hard-code any of my characters. Make the core useful without AI, Blizzard OAuth, or third-party addons. Implement safe, opt-in import adapters for Alts Forever and other existing addon data, and a standalone, source-visible Lua addon with a versioned data-only bridge to a cross-platform local companion. Support local desktop and self-hosted deployments; use SQLite by default with a verified Chronicle kernel setup. Build market, craft, disenchant, professions, farming and timer intelligence, then the entire player guide/progression platform as specified. Optional AI and MCP must be grounded in deterministic app tools and consented data.

Create the repo, docs, CI, tests and release workflows; prepare a real tested `ForeverAtlas` zip for CurseForge and a desktop/self-hosted distribution. Publish only with real authorization, compatible client verification and approved CurseForge project/token; if blocked, deliver the artifacts and exact manual steps. No botting, protected API bypass, secret extraction, arbitrary Lua execution, unauthorized scraping or automated gameplay. Use verified provider contracts and terms. Report what has really been implemented, actual commands/test results, release status and exact blockers in `docs/STATUS.md`. Do not invent URLs, tests or releases. Continue implementing instead of asking for nonessential decisions; make reversible assumptions and document them. If a credential or human approval is essential, continue local work and record the blocker.

Start by running the safe preflight and bootstrap in Part II of the master specification. Keep a copy of the full handoff in the repository's docs/design and docs/product directories; use the full spec as the source of truth. Commit reviewable slices and leave clear instructions for the next agent session.

## Contents

- `FOREVER_ATLAS_MASTER_SPEC.md`: complete product, engineering, UX and implementation directive (20,000+ words).
- `design-preview.html`: offline clickable design reference, synthetic data; open in any modern browser.
- `design-tokens.json`: starting product palette and UI tokens; map to verified Cratis/MUI APIs.

This package does not contain a built application, a created GitHub repository or a published CurseForge addon. The coding agent is instructed to create and validate these on the work computer, subject to credentials and release approvals.

- `screenshots/`: six visual references from the browser prototype (Today, Market, Workshop, Progression, Onboarding and Addon).
- `QA.md`: prototype checks and remaining integration gates.
