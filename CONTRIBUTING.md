# Contributing to Forever Atlas

Forever Atlas is a local-first companion for World of Warcraft: Forever: an in-game addon that observes what the client exposes, and a local app that imports your snapshots. See [README.md](README.md) for setup. The project is MIT-licensed; see [LICENSE](LICENSE).

## Develop locally

Follow the quick start in the [README](README.md#try-it-in-the-demo-workspace). For frontend hot reload, leave the app host running and run `yarn dev` from `ForeverAtlas/`. Vite serves `http://localhost:9000` and proxies `/api`, `/.cratis` and `/swagger` to the backend on `http://localhost:5000`.

## Verify

From the repository root:

```bash
dotnet restore
dotnet build ForeverAtlas.sln -c Release --no-restore
git diff --exit-code -- 'ForeverAtlas/**/*.ts'
dotnet ForeverAtlas.Specs/bin/Release/net11.0/ForeverAtlas.Specs.dll
(cd ForeverAtlas && yarn install --immutable && yarn build && yarn lint)
node --test 'ForeverAtlas/**/*.test.mjs' scripts/local-backup.test.mjs
bash scripts/package-addon.sh
node scripts/verify-addon.mjs dist/ForeverAtlas-[0-9]*.zip
(cd dist && shasum -a 256 -c ForeverAtlas-*.zip.sha256)
```

The build regenerates the Arc TypeScript proxies; update the backend source rather than hand-editing generated files. The specs use the xUnit v3 executable runner, not `dotnet test`. The packaging script checks Lua syntax if a Lua compiler is installed; CI requires Lua 5.1.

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
