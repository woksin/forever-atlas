# Browser smoke suite

Use a disposable checkout and Chronicle store. The suite creates workspaces and seeds synthetic market data; do not point it at a personal or production instance.

From the repository root, after enabling Corepack:

```sh
dotnet build ForeverAtlas.Composition -c Release -p:CratisProxiesSkip=true
(cd ForeverAtlas && yarn install --immutable && yarn build)
dotnet run --project ForeverAtlas.Composition -c Release --no-build
```

In a second terminal:

```sh
cd e2e
yarn install
yarn playwright install chromium
yarn test
```

The integration build runs `yarn install` in `e2e/` to generate the initial lockfile; no lockfile was generated in this change. The suite connects directly to the local backend (default `http://localhost:5000`; override with `ATLAS_E2E_URL`). It uses the same app and store for both workspaces so isolation assertions can catch data leaking between them. To run one viewport/theme, use `yarn test --project=390-dark`.

The HTML report is in `playwright-report/` and is uploaded by the [Browser E2E workflow](../.github/workflows/e2e.yml). See [ADR 0285](../docs/adr/0285-core-browser-smoke.md) for the scope and known Market isolation risk.
