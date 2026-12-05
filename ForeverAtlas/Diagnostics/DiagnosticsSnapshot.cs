using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Market.Sources.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ForeverAtlas.Diagnostics;

/// <summary>
/// Composes the health checks from existing read models and readiness, then redacts them. The result is name-free by
/// construction; the redaction pass is the guarantee. A check that cannot be read reports "unavailable" without exception text.
/// </summary>
public sealed class DiagnosticsSnapshot(
    ForeverAtlasDbContext db, IReadModels readModels, HealthCheckService health, IConfiguration configuration, TimeProvider clock)
{
    const int MaxRows = 50;
    const int MaxFiles = 5000;

    public async Task<JsonObject> Build(CancellationToken cancellationToken)
    {
        var terms = new List<string>();
        var checks = new JsonObject
        {
            ["app"] = App(),
            ["chronicle"] = await Check(() => Chronicle(cancellationToken)),
            ["counts"] = await Check(async () => await Counts(cancellationToken)),
            ["imports"] = await Check(async () => await Imports(terms, cancellationToken)),
            ["connector"] = await Check(async () => await Connector(cancellationToken)),
            ["marketSources"] = await Check(MarketSources),
            ["features"] = await Check(Features),
            ["disk"] = await Check(() => Task.FromResult<JsonNode>(Disk()))
        };
        return (JsonObject)DiagnosticsRedaction.Redact(checks, terms)!;
    }

    static async Task<JsonNode> Check(Func<Task<JsonNode>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return new JsonObject { ["status"] = "unavailable" };
        }
    }

    static JsonNode App() => new JsonObject
    {
        ["version"] = typeof(DiagnosticsSnapshot).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(DiagnosticsSnapshot).Assembly.GetName().Version?.ToString(),
        ["runtime"] = RuntimeInformation.FrameworkDescription,
        ["os"] = RuntimeInformation.OSDescription,
        ["architecture"] = RuntimeInformation.OSArchitecture.ToString()
    };

    async Task<JsonNode> Chronicle(CancellationToken cancellationToken)
    {
        var report = await health.CheckHealthAsync(entry => entry.Name == "chronicle", cancellationToken);
        return new JsonObject
        {
            ["status"] = report.Entries.Count == 0 ? "notConfigured" : report.Status.ToString(),
            ["source"] = "readiness check; does not show that projections are current"
        };
    }

    async Task<JsonNode> Counts(CancellationToken cancellationToken)
    {
        var workspaces = await readModels.Current<ForeverAtlas.Workspaces.Workspace.Listing.Workspace>();
        return new JsonObject
        {
            ["workspaces"] = workspaces.Count(),
            ["demoWorkspaces"] = workspaces.Count(workspace => workspace.IsDemo),
            ["characters"] = await db.CharacterDirectory.CountAsync(cancellationToken)
        };
    }

    async Task<JsonNode> Imports(List<string> terms, CancellationToken cancellationToken)
    {
        var characters = await db.CharacterDirectory.OrderByDescending(character => character.LastObservedAt).Take(MaxRows)
            .Select(character => new { character.Name, character.LastObservedAt, character.IsDemo }).ToArrayAsync(cancellationToken);
        terms.AddRange(characters.Select(character => character.Name.Value));
        var batches = await db.ImportBatches.OrderByDescending(batch => batch.ImportedAt).Take(MaxRows)
            .Select(batch => new { batch.SourceName, batch.SourceVersion, batch.ImportedAt, batch.IsDemo }).ToArrayAsync(cancellationToken);

        // Characters are labelled by order only, never by name.
        return new JsonObject
        {
            ["limit"] = MaxRows,
            ["lastObservedPerCharacter"] = new JsonArray(characters.Select((character, index) => (JsonNode)new JsonObject
            {
                ["character"] = $"character-{index + 1}", ["lastObservedAt"] = character.LastObservedAt, ["isDemo"] = character.IsDemo
            }).ToArray()),
            ["recentImports"] = new JsonArray(batches.Select(batch => (JsonNode)new JsonObject
            {
                ["source"] = batch.SourceName.Value, ["sourceVersion"] = batch.SourceVersion.Value, ["importedAt"] = batch.ImportedAt, ["isDemo"] = batch.IsDemo
            }).ToArray())
        };
    }

    async Task<JsonNode> Connector(CancellationToken cancellationToken)
    {
        var last = await db.ImportBatches.Where(batch => batch.ViaConnector == true)
            .OrderByDescending(batch => batch.ImportedAt).Select(batch => (DateTimeOffset?)batch.ImportedAt).FirstOrDefaultAsync(cancellationToken);
        return new JsonObject { ["lastImportedAt"] = last, ["meaning"] = "last connector import recorded; not live connection status" };
    }

    async Task<JsonNode> MarketSources()
    {
        var sources = (await readModels.Current<SourceHealth>()).OrderByDescending(source => source.LastAttemptAt).Take(MaxRows).ToArray();
        return new JsonArray(sources.Select(source => (JsonNode)new JsonObject
        {
            ["provider"] = source.ProviderId.Value,
            ["isFixture"] = source.IsFixture,
            ["schemaVersion"] = source.SchemaVersion,
            ["lastAttemptAt"] = source.LastAttemptAt,
            ["lastSuccessAt"] = source.LastSuccessAt,
            ["lastDataAt"] = source.LastDataAt,
            ["lastFailureClass"] = source.LastFailureClass,
            ["consecutiveFailures"] = source.ConsecutiveFailures
        }).ToArray());
    }

    async Task<JsonNode> Features()
    {
        var mcp = configuration.GetSection("Advisor:Mcp");
        var providers = (await readModels.Current<AiProviderSettings>()).Count(settings => settings.Kind is not null);
        return new JsonObject
        {
            ["mcpEnabled"] = McpGrant.Read(mcp, clock) is not null,
            ["aiProvidersConfigured"] = providers
        };
    }

    static JsonNode Disk()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas");
        var result = new JsonObject { ["location"] = "local application data/ForeverAtlas" };
        if (Directory.Exists(path))
        {
            long bytes = 0;
            var files = 0;
            foreach (var file in new DirectoryInfo(path).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }))
            {
                if (++files > MaxFiles) break;
                bytes += file.Length;
            }

            result["bytes"] = bytes;
            result["truncated"] = files > MaxFiles;
        }

        var root = Path.GetPathRoot(path);
        if (root is not null) result["freeBytes"] = new DriveInfo(root).AvailableFreeSpace;
        return result;
    }
}
