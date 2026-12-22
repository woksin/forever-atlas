# Cratis baseline

The baseline is the Cratis Aspire C# template with SQLite and .NET 11. The equivalent scaffold command is:

```bash
dotnet new cratis-aspire -n ForeverAtlas --Database SQLite --Framework net11.0
```

Forever Atlas uses Cratis/Arc `25.55.0` and Chronicle client `19.237.3`, with the kernel pinned to `19.237.3`. The scaffold uses CLI `3.167.0` and templates `1.9.2`. `.cratis/ai.json` selects `cratis/application/csharp` and `cratis/documentation` with C#, TypeScript and React. `cratis ai status` reports installed guidance; `cratis ai update` refreshes the managed files. These commands are not required to run the app.

## Conventions and framework behavior

| Plan fact | Baseline |
| --- | --- |
| F1–F3 | Use `[EventType]` records for facts and model-bound `[Command]` records with an instance `Handle`, not a separate handler. Target the event source with `ICanProvideEventSourceId`, a typed `EventSourceId<T>`, or Chronicle `[Key]`; a property just called `Id` is not enough. Use `CommandValidator<T>` for validation. |
| F4–F5 | A nullable read model parameter in `Handle` or `Provide` supports a key-based decision read. `CratisReadProtection` is `On` to guard appends based on those reads. Repeating an already accepted command can succeed without appending any event. |
| F6–F8 | Self-reducing `[ReadModel]` records use a pure static `Reduce`, keyed by event source. Use `EventContext` for occurrence time and source ID. For direct mappings use `[FromEvent<E>]` and `[SetFromContext<E>]`. Arc discovers static read-model queries with supported return shapes: direct values, sequences, `Task<T>`, and `ISubject<T>` for observable queries. `IAsyncEnumerable<T>` has no generated proxy; bare `IObservable<T>`, `ValueTask<T>`, and custom envelopes are not discovered. |
| F9–F10 | SQLite's EF change notifier sees in-process writes only; Chronicle runs separately. Use `IReadModels.Observe<T>` for stored live models and `GetInstanceById<T>` for keyed reads. Observe filters in the client and does not page. See [ADR 0004](../decisions/0004-live-queries-via-chronicle-readmodels.md). Atlas no longer reads Chronicle tables through EF at all; see [ADR 0361](../decisions/0361-chronicle-data-in-a-named-volume.md). |
| F11–F12 | Chronicle creates a table per stored read model; its default naming policy pluralizes the type name and preserves property names. Scalars are typed columns, the key is the primary key, and nested or collection values are JSON `TEXT` on SQLite. EF's `BaseDbContext` applies `[Json]`, concepts and GUID conversions; JSON casing can differ from Chronicle. Use `ReadOnlyDbContext` only for reads. |
| F13–F15 | Types use `ConceptAs<T>` or `EventSourceId<T>` for identity. Organize by `<Module>/<Feature>/<Slice>`, one model-bound command per slice namespace to keep routes stable. A namespace change can change observer identity. The build generates `<Slice>.ts` next to C#; React uses the generated command/query hooks. Keep proxy and backend route segment settings aligned. |
| F16–F18 | Executable xUnit v3 `mtp-off` specs live in `ForeverAtlas.Specs`. Use `Establish`, `Because`, and `[Fact] should_*`; await async assertions. `CommandScenario<T>` asserts appends and allows a fixed clock; `ReadModelScenario<T>` exercises discovered reducers/projections with given events. EF specs use a real open in-memory SQLite connection, not substituted `DbSet`s. |
| F19 | Use Cratis-owned composites and the MUI renderer adapter in the slots it supports. Check the installed adapter's exported names and peer dependencies; direct MUI needs its own `ThemeProvider`. See [ADR 0002](../decisions/0002-component-renderer.md). |

## Gates

```bash
dotnet restore
dotnet build ForeverAtlas.sln -c Release --no-restore
git diff --exit-code -- 'ForeverAtlas/**/*.ts'
dotnet ForeverAtlas.Specs/bin/Release/net11.0/ForeverAtlas.Specs.dll
(cd ForeverAtlas && yarn install --immutable && yarn build && yarn lint)
bash scripts/package-addon.sh
unzip -l dist/ForeverAtlas-0.1.0.zip
(cd dist && shasum -a 256 -c ForeverAtlas-*.zip.sha256)
```

The packaging script checks all addon Lua with `luac5.1 -p` (or `luac -p`) when installed. CI installs Lua 5.1 so that check is required there. If installed, run `actionlint .github/workflows/ci.yml` locally when changing the workflow. The workflow uses official setup actions rather than a Cratis reusable release workflow: this gate builds and tests a single solution and packages an addon, without publishing.

The automated specs test app behavior without starting Docker, a Chronicle kernel or a browser. For a manual smoke check, start the app host with `dotnet run --project ForeverAtlas.Composition` while Docker is running. Check demo load, fixture preview and import, duplicate import as a no-op, live roster updates, and persistence after restarting.
