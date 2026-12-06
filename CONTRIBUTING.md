# Contributing to Forever Atlas

Forever Atlas is a local-first companion for World of Warcraft: Forever: an in-game addon that observes what the client exposes, and a local app that imports your snapshots. See [README.md](README.md) for setup and verification commands. The project is MIT-licensed; see [LICENSE](LICENSE).

## No-automation policy

The addon and app never automate gameplay, botting or protected actions. They do not click, send input or call game transaction APIs on your behalf; any transaction is completed by the player with the game's own controls (see [ADR 0137](docs/decisions/0137-addon-qol.md) and the [master spec](docs/product/MASTER_SPEC.md)). Pull requests that add such behaviour are rejected, including opt-in variants.

## Reporting bugs

Use the issue templates (bug report, integration compatibility, feature request). Include app, addon and schema versions from Settings and a **redacted** support bundle only. Never paste SavedVariables, account names, private realm or character names, tokens or file paths.

## Security

Do not open a public issue for vulnerabilities. Follow [SECURITY.md](SECURITY.md) or report privately via [GitHub Security Advisories](https://github.com/woksin/forever-atlas/security/advisories/new).

## Language

UI strings must be provided in English (en) and Norwegian Bokmål (nb), in the app and in the addon locales.

## Pull requests

Fill in the pull request template. Link the backlog item (B-xxx, see [docs/product/BACKLOG.md](docs/product/BACKLOG.md)) or issue, and use bare issue references without auto-close keywords.

## Labels and milestones

Each pull request carries exactly one release label: `major`, `minor`, `patch` or `no-release`.

Milestones mirror the roadmap ([milestone index](docs/design/milestones/README.md)):

| Milestone | Name |
| --- | --- |
| M0 | Foundation |
| M1 | Account bridge |
| M2 | Market terminal |
| M3 | Workshop |
| M4 | Farming and agenda |
| M5 | Today advisor |
| M6 | Public alpha delivery |
| M7 | Progression |
| M8 | Content and forecasting |
| M9 | AI and MCP |
| M10 | Complete guide |
