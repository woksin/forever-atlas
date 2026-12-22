# Forever Atlas

Forever Atlas is a local-first companion for World of Warcraft: Forever. The M0–M1 foundation is building a character roster and account overview from snapshots you choose to import. The addon observes what the client exposes; it does not play the game or require a Blizzard login. No cloud account or AI service is required.

The planned import is local and manual: you choose a SavedVariables file, preview it, and confirm the import into the local Chronicle/SQLite store. Treat SavedVariables as private: they contain character names and observations. The companion does not need your game credentials. See [branch status](docs/STATUS.md) for implementation and verification progress.

For the developer-preview release bundle, see [alpha operations](docs/operations/README.md), [security limitations](SECURITY.md) and the [privacy notice](docs/operations/privacy.md).

## Screenshots

The images below show the built-in demo workspace (synthetic data, dark theme). The original design mockups are in `docs/design/screenshots/`.

| | |
| --- | --- |
| ![Characters roster with demo characters](docs/screenshots/characters.png) | ![Market screener with fixture prices](docs/screenshots/market.png) |
| ![Progression overview for three demo characters](docs/screenshots/progression.png) | ![Agenda with cooldowns, reminders and expiries](docs/screenshots/agenda.png) |
| ![Workshop with saved plans and craft-or-buy table](docs/screenshots/workshop.png) | ![Professions matrix](docs/screenshots/professions.png) |

Agenda on a phone-sized screen:

![Agenda on a 390 px wide screen](docs/screenshots/agenda-mobile.png)

## User documentation

Start with the [user guide](docs/user/README.md): [getting started](docs/user/getting-started.md), [feature tour](docs/user/features.md), [addon guide](docs/user/addon.md), [privacy](docs/user/privacy.md), [known limitations](docs/user/limitations.md) and [troubleshooting](docs/user/troubleshooting.md). A static [website](website/index.html) links to the same pages.

## Run locally

- Install the .NET 11 SDK and start Docker. Aspire runs the Chronicle development container and keeps its databases in a Docker volume named after this checkout; `chronicle-data/` holds the app's own files. Back up both, and avoid `docker volume prune -a`, which can delete the volume. See [earlier data in the source run](docs/operations/troubleshooting.md#earlier-data-in-the-source-run). Use the development container on a trusted machine.
- Use Node.js 24 (as in CI) with Corepack. The frontend tooling accepts Node.js `^20.19.0` or `>=22.12.0`. Corepack uses the Yarn version declared in `ForeverAtlas/package.json`.
- If the local Aspire HTTPS certificate is not trusted, follow the .NET development certificate setup for your platform.

Install the frontend dependencies once, then start the Aspire app host from the repository root:

```bash
corepack enable
(cd ForeverAtlas && yarn install --immutable)
dotnet run --project ForeverAtlas.Composition
```

Open the Aspire dashboard link printed in the terminal. It lists the backend endpoint and resource logs, traces, and metrics. For frontend hot reload, leave the app host running and run `yarn dev` from `ForeverAtlas/`. Vite serves `http://localhost:9000` and proxies `/api`, `/.cratis`, and `/swagger` to the backend on `http://localhost:5000`.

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

## Install the addon

Extract `ForeverAtlas-<version>.zip` into the game's `Interface/AddOns` folder so `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc` exists. Enable Forever Atlas in the client, log in, and use `/fatlas status`. When ready, run `/fatlas export` and log out or `/reload` so the client writes the file. See the [addon guide](addon/ForeverAtlas/README.md) and [format v1](docs/integrations/addon-savedvariables-v1.md).

### Send a waypoint route to the addon

In **Farming → TomTom waypoint export**, generate a route from imported GatherMate2 nodes and select **Send to addon**. Write the downloaded JSON with `Connector write-route --from <relative-json>`, reload the game manually, then open **Route** in Forever Atlas. With TomTom installed and loaded, select **Add to TomTom** to create pins. See [Route cache setup and limits](docs/integrations/addon-route-v1.md). The text export still works independently.

## Known limitations

- **Unverified in a live Forever client.** The TOC interface number and the available game APIs still need client verification. The addon is not listed on CurseForge; use the zip for testing.
- Snapshots are not live. Unobserved bank data is unknown, not empty; professions are partial. Missing realm data is not inferred.
- No file watcher, Alts Forever import, market data, or recommendation generation is included in this milestone.

For framework details, see the [Cratis documentation](https://www.cratis.io) and the [Forever Atlas engineering baseline](docs/engineering/cratis-baseline.md). The addon is MIT-licensed; see its [license](addon/ForeverAtlas/LICENSE).
