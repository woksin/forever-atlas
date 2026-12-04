# ForeverAtlas

A full-stack web application built with Cratis Arc and Chronicle, orchestrated for local development by an Aspire app host.

Read protection is `On` by default: supported read models taken by commands and validators guard the command's append. To measure without enforcing protection, set `<CratisReadProtection>Measure</CratisReadProtection>` in `ForeverAtlas/ForeverAtlas.csproj`; set it to `Off` to disable it. See [read protection and its limits](https://www.cratis.io/arc/backend/csharp/chronicle/consistency/).

## Documentation and help

Read the [Cratis documentation](https://www.cratis.io), or join the [Cratis Discord](https://discord.gg/kt4AMpV8WV) to ask questions and get help from the Cratis team and other developers.

## Prerequisites

- .NET 11 SDK (the projects target `net11.0`)
- Docker (the Aspire app host runs Chronicle and any database as containers)
- Node.js `^20.19.0` or `>=22.12.0` and a package manager (yarn, pnpm, or npm)

## Getting started

1. Install the frontend dependencies:

   ```bash
   cd ForeverAtlas
   yarn install
   cd ..
   ```

   The folder's `.yarnrc.yml` sets `nodeLinker: node-modules`, so Yarn 2 and later install into `node_modules`; the TypeScript 7 compiler cannot resolve Yarn's default Plug'n'Play installs.

2. Run the application through the Aspire app host:

   ```bash
   dotnet run --project ForeverAtlas.Composition
   ```

   Aspire starts Chronicle, its database, and the backend, and prints the dashboard address with a one-time login token, such as `https://localhost:57075/login?t=...`. The port changes between runs; open the link from the terminal to see every resource with its logs and telemetry.

3. For hot reload during frontend development, start the Vite dev server:

   ```bash
   cd ForeverAtlas
   yarn dev
   ```

   Vite serves the frontend on `http://localhost:9000` and forwards `/api`, `/.cratis`, and `/swagger` to `http://localhost:5000`.

## Telemetry

The backend reports traces, metrics, and logs through the shared Cratis OpenTelemetry setup (`AddCratisOpenTelemetry` in `ForeverAtlas.Infrastructure/Extensions.cs`). It listens to every `Cratis.*` activity source and meter, such as the `cratis.arc.command.execute` span for each command, alongside ASP.NET Core, HTTP client, and runtime instrumentation.

To see it, run the app host as in step 2 and open the dashboard link from the terminal. Use **Traces** for Cratis and request spans, **Metrics** for meters, and **Structured logs** for application logs; filter on the backend resource to hide Chronicle and database noise.

Aspire sets `OTEL_EXPORTER_OTLP_ENDPOINT` for every project it starts, which turns on OTLP export to the dashboard. Without that setting, for example when you run the backend on its own, the backend collects telemetry but exports nothing.

## Choosing a database

MongoDB is the default. To use another database, pass `--Database` when you create the solution:

```bash
dotnet new cratis-aspire --Database PostgreSQL
dotnet new cratis-aspire --Database MsSql
dotnet new cratis-aspire --Database SQLite
```

The choice determines:

- Which Arc read-model integration the backend uses: MongoDB, or Entity Framework Core with `Cratis:Chronicle:DefaultSinkTypeId` set to `SQL`.
- How the app host provisions Chronicle. It always runs the Chronicle development image, with its embedded MongoDB for the default, or storing its data in a PostgreSQL or SQL Server container or in SQLite files in a `chronicle-data` folder next to the solution.
- Which connections the backend receives: the Chronicle address with the development client credentials, plus the embedded MongoDB, or the `chronicle+ForeverAtlas` database Chronicle projects read models into.

## AI assistance

This solution ships with a `.cratis/ai.json` that selects its Cratis AI profiles, languages, and coding-agent harnesses.

1. Make sure the Cratis CLI is installed; see [https://www.cratis.io/cli/](https://www.cratis.io/cli/).
2. From the solution folder, run:

   ```bash
   cratis ai update
   ```

This installs the Cratis-managed AI rules, skills, and harness integration for the selected coding agents, such as `AGENTS.md` and the `.claude/`, `.cursor/`, `.github/`, `.opencode/`, and `.pi/` folders, and records everything it installed in `.cratis/ai.manifest.json`. Commit the installed content with your project. If you scaffolded with `cratis new`, this step has already run.

Re-run `cratis ai update` whenever you want the latest guidance; it only touches Cratis-managed files, never yours. `cratis ai status` shows what is installed and whether a newer revision is available.

## Project Structure

```shell
ForeverAtlas.sln                          - Solution file
ForeverAtlas/                             - Main web application
  ForeverAtlas.csproj                     - .NET project file
  Program.cs                              - Application entry point
  GlobalUsings.cs                         - Global using directives
  ForeverAtlasDbContext.cs                - Entity Framework Core context for the SQL database choices
  appsettings.json                        - Configuration
  package.json                            - Frontend dependencies and scripts
  tsconfig.json                           - TypeScript configuration
  eslint.config.mjs                       - Lint configuration
  App.tsx, Home.tsx                       - Root React component and home page
  .frontend/                              - Frontend application shell
    index.html                            - HTML entry point
    main.tsx                              - React entry point
    index.css                             - Global styles
    vite.config.ts                        - Vite configuration
  <Module>/                               - A domain module
    <Feature>/                            - A vertical slice
      <Feature>.tsx                       - React composition page
      <Feature>.cs                        - Backend C# code
      index.ts                            - TypeScript barrel export
      <Slice>/                            - Sub-slice
        ...
ForeverAtlas.Composition/                 - Aspire AppHost (orchestration)
  ForeverAtlas.Composition.csproj         - Aspire AppHost project file
  Program.cs                              - Aspire resource configuration
ForeverAtlas.Infrastructure/              - Shared service defaults
  ForeverAtlas.Infrastructure.csproj      - Infrastructure project file
  Extensions.cs                           - OpenTelemetry, health checks, resilience, service discovery
```

## Architecture

### ForeverAtlas (Main Application)

The main web application contains all domain logic organized as vertical slices. Each feature has its own folder with:

- C# backend code (commands, events, projections, reactors)
- TypeScript/React frontend components
- Generated proxy files for type-safe API access

### ForeverAtlas.Composition (Aspire AppHost)

The Aspire AppHost project orchestrates all services. It defines how Chronicle, the backend, and other infrastructure services start up and connect to each other. This is the entry point for running the full application stack.

### ForeverAtlas.Infrastructure (Service Defaults)

Shared infrastructure configuration applied to all services:

- **OpenTelemetry** — distributed tracing, metrics, and structured logging through the shared `Cratis.OpenTelemetry` setup
- **Health checks** — `/health` and `/alive` endpoints, mapped in the Development environment only
- **Service discovery** — automatic service resolution via Aspire
- **HTTP resilience** — retry policies and circuit breakers

## Vertical Slices

Each feature is organized as a vertical slice: all backend and frontend code for a behavior lives together.

```shell
SomeModule/
  SomeFeature/
    SomeId.cs                 - Strongly-typed identity (EventSourceId<Guid>)
    SomeName.cs               - Domain concept (strongly-typed value)
    SomeFeature.tsx           - React page component
    index.ts                  - Barrel export
    Registration/
      Registration.cs         - Register command, Registered event, reactor
      Registration.ts         - Generated TypeScript proxy for Register
      RegisterDialog.tsx      - React dialog component
      index.ts                - Barrel export
    Listing/
      Listing.cs              - Read model, projection, and AllListings query
      Listing.ts              - Generated TypeScript proxy for the query
      ListingPage.tsx         - React listing page component
      index.ts                - Barrel export
```

## TypeScript proxy generation

The `Cratis` package brings in `Cratis.Arc.ProxyGenerator.Build`, which regenerates the TypeScript proxies on every `dotnet build`. `ForeverAtlas/ForeverAtlas.csproj` writes each proxy next to the C# file that declares it and uses the same route settings as `Cratis:Arc:GeneratedApis` in `appsettings.json`, with `SegmentsToSkipForRoute` set by `PostConfigure<ArcOptions>` in `Program.cs`; change the paired settings together, or the proxies call routes the backend does not map. See the [Arc proxy generator configuration](https://www.cratis.io/arc/backend/csharp/proxy-generation/configuration/).

MSBuild counts the segments of `RootNamespace` for `CratisProxiesSegmentsToSkip`. After `AddCratis`, `Program.cs` post-configures `SegmentsToSkipForRoute` from the same dotted namespace, so a name like `Contoso.Shop` gets `2`, with no fixed segment limit. If you change the root namespace, update both `RootNamespace` in the project file and the namespace string in `Program.cs`.

## Learn More

- [Cratis Arc documentation](https://www.cratis.io/arc/)
- [Arc ASP.NET Core configuration](https://www.cratis.io/arc/backend/csharp/asp-net-core/configuration/)
- [Arc proxy generator configuration](https://www.cratis.io/arc/backend/csharp/proxy-generation/configuration/)
- [Arc model-bound commands](https://www.cratis.io/arc/backend/csharp/commands/model-bound/)
- [Arc model-bound queries](https://www.cratis.io/arc/backend/csharp/queries/model-bound/)
- [Chronicle documentation](https://www.cratis.io/chronicle/)
- [Cratis templates documentation](https://www.cratis.io/templates/)
- [Aspire documentation](https://learn.microsoft.com/en-us/dotnet/aspire/)
