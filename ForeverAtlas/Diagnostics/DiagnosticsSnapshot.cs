using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Settings.Addons.Report;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ForeverAtlas.Diagnostics;

/// <summary>
/// Composes health checks from existing read models and readiness, then redacts their free text.
/// A failed check reports the exception class, never the exception message.
/// </summary>
public sealed class DiagnosticsSnapshot(
    IReadModels readModels, HealthCheckService health, IConfiguration configuration, TimeProvider clock)
{
    const int MaxRows = 50;
    const int MaxReadRows = 2_000;
    const int DetailPageSize = 25;
    const int MaxFiles = 5000;

    static readonly Regex _sourceVersion = new(@"\A[0-9]+(?:\.[0-9]+)*\z", RegexOptions.NonBacktracking, TimeSpan.FromMilliseconds(50));

    public async Task<JsonObject> Build(CancellationToken cancellationToken) =>
        (await BuildWithTerms(cancellationToken)).Checks;

    internal async Task<(JsonObject Checks, string[] Terms)> BuildWithTerms(CancellationToken cancellationToken)
    {
        var (terms, limitation) = await ReadRedactionTerms(cancellationToken);
        var includeFreeText = limitation is null;
        var checks = new JsonObject
        {
            ["app"] = App(includeFreeText),
            ["chronicle"] = await Check(() => Chronicle(cancellationToken)),
            ["counts"] = await Check(() => Counts(cancellationToken)),
            ["imports"] = await Check(() => Imports(cancellationToken)),
            ["clientApiProbe"] = await Check(() => ClientApiProbe(cancellationToken)),
            ["ownAddonCost"] = await Check(() => OwnAddonCost(cancellationToken)),
            ["connector"] = await Check(() => Connector(cancellationToken)),
            ["ownAddonInstall"] = await Check(() => OwnAddonInstall(cancellationToken)),
            ["addonObserverErrors"] = await Check(() => ObserverErrors(cancellationToken)),
            ["marketSources"] = await Check(() => MarketSources(includeFreeText)),
            ["features"] = await Check(Features),
            ["disk"] = await Check(() => Task.FromResult(Disk()))
        };
        if (limitation is not null) checks["redaction"] = limitation;
        return ((JsonObject)DiagnosticsRedaction.Redact(checks, terms)!, terms);
    }

    async Task<(string[] Terms, JsonObject? Limitation)> ReadRedactionTerms(CancellationToken cancellationToken)
    {
        try
        {
            // Read all projected names and account aliases, up to 2,000 rows per projection, not just the 50 displayed.
            // One extra row detects overflow; on overflow or read failure do not include arbitrary text in the checks.
            var names = (await readModels.Current<CharacterDirectoryEntry>().WaitAsync(cancellationToken))
                .Select(character => character.Name).Take(MaxReadRows + 1).ToArray();
            if (names.Length <= MaxReadRows)
            {
                var terms = names.Select(name => name.Value).ToList();
                if (await AddDetailTerms(terms, cancellationToken)) return (terms.ToArray(), null);
            }
            return ([], new JsonObject { ["status"] = "limitExceeded", ["limit"] = MaxReadRows });
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return ([], Unavailable(exception));
        }
    }

    async Task<bool> AddDetailTerms(List<string> terms, CancellationToken cancellationToken)
    {
        // Details contain inventory, so fetch small, aligned pages instead of one large Chronicle response.
        for (var skip = 0; skip < MaxReadRows; skip += DetailPageSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = (await readModels.Materialized.GetInstances<CharacterDetail>(skip, DetailPageSize)).ToArray();
            terms.AddRange(page.Select(character => character.Name.Value));
            terms.AddRange(page.Select(character => character.AccountAlias?.Value).OfType<string>());
            terms.AddRange(page.Select(character => character.ClientBuild?.Realm).OfType<string>());
            terms.AddRange(page.Select(character => character.ClientBuild?.NormalizedRealm).OfType<string>());
            if (page.Length < DetailPageSize) return true;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return !(await readModels.Materialized.GetInstances<CharacterDetail>(MaxReadRows, 1)).Any();
    }

    static async Task<JsonNode> Check(Func<Task<JsonNode>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Unavailable(exception);
        }
    }

    static JsonObject Unavailable(Exception exception) => new() { ["status"] = "unavailable", ["errorClass"] = exception.GetType().Name };

    static JsonNode App(bool includeFreeText) => new JsonObject
    {
        ["version"] = includeFreeText ? typeof(DiagnosticsSnapshot).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(DiagnosticsSnapshot).Assembly.GetName().Version?.ToString() : null,
        ["runtime"] = includeFreeText ? RuntimeInformation.FrameworkDescription : null,
        ["os"] = includeFreeText ? RuntimeInformation.OSDescription : null,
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
            ["characters"] = (await readModels.Current<CharacterDirectoryEntry>().WaitAsync(cancellationToken)).Count
        };
    }

    async Task<JsonNode> OwnAddonCost(CancellationToken cancellationToken)
    {
        var page = (await readModels.Materialized.GetInstances<CharacterAddonCost>(0, MaxRows + 1).WaitAsync(cancellationToken)).ToArray();
        var readings = new JsonArray();
        foreach (var character in page.Take(MaxRows))
        {
            var reading = character.Reading;
            if (!reading.IsValid()) continue;
            readings.Add(new JsonObject
            {
                ["characterNumber"] = readings.Count + 1,
                ["observedAt"] = reading.ObservedAt,
                ["memoryKiB"] = JsonValue.Create(reading.MemoryKiB),
                ["cpuMilliseconds"] = JsonValue.Create(reading.CpuMilliseconds),
                ["savedVariablesEstimatedBytes"] = JsonValue.Create(reading.SavedVariablesEstimatedBytes)
            });
        }
        return new JsonObject
        {
            ["status"] = readings.Count > 0 ? "partial" : "unknown",
            ["unverified"] = true,
            ["answer"] = "Unknown: these cached counters do not show whether Atlas is slowing the game down.",
            ["truncated"] = page.Length > MaxRows,
            ["readings"] = readings
        };
    }

    async Task<JsonNode> ClientApiProbe(CancellationToken cancellationToken)
    {
        var page = (await readModels.Materialized.GetInstances<WorkspaceContents>(0, MaxRows + 1).WaitAsync(cancellationToken)).ToArray();
        var intervals = page.Take(MaxRows).Where(workspace => !workspace.IsDeleted && !workspace.IsDemo)
            .SelectMany(workspace => workspace.ClientObservations?.Capabilities ?? []).Where(row => row.IsValid())
            .GroupBy(row => row.Key).Select(rows => rows.Aggregate((first, next) => first.With(next)))
            .OrderBy(row => row.Group, StringComparer.Ordinal).ThenBy(row => row.State, StringComparer.Ordinal);
        var rows = new JsonArray();
        foreach (var interval in intervals)
            rows.Add(new JsonObject
            {
                ["group"] = interval.Group,
                ["state"] = interval.State,
                ["firstSeenAt"] = interval.FirstSeenAt,
                ["lastSeenAt"] = interval.LastSeenAt
            });
        return new JsonObject { ["verified"] = false, ["truncated"] = page.Length > MaxRows, ["rows"] = rows };
    }

    async Task<JsonNode> Imports(CancellationToken cancellationToken)
    {
        // Rank timestamps only within a bounded scan.
        var characters = (await readModels.Current<CharacterDirectoryEntry>().WaitAsync(cancellationToken))
            .OrderBy(character => character.Id.Value).Take(MaxReadRows + 1).ToArray();
        var batches = (await readModels.Current<ImportBatch>().WaitAsync(cancellationToken))
            .OrderBy(batch => batch.Id.Value).Take(MaxReadRows + 1).ToArray();

        // Characters are labelled by order only, never by name.
        return new JsonObject
        {
            ["limit"] = MaxRows,
            ["scanTruncated"] = characters.Length > MaxReadRows || batches.Length > MaxReadRows,
            ["lastObservedPerCharacter"] = new JsonArray(characters.Take(MaxReadRows).OrderByDescending(character => character.LastObservedAt)
                .Take(MaxRows).Select((character, index) => (JsonNode)new JsonObject
                {
                    ["character"] = $"character-{index + 1}", ["lastObservedAt"] = character.LastObservedAt, ["isDemo"] = character.IsDemo
                }).ToArray()),
            ["recentImports"] = new JsonArray(batches.Take(MaxReadRows).OrderByDescending(batch => batch.ImportedAt)
                .Take(MaxRows).Select(ImportSummary).ToArray())
        };
    }

    static JsonNode ImportSummary(ImportBatch batch)
    {
        var result = new JsonObject { ["importedAt"] = batch.ImportedAt, ["isDemo"] = batch.IsDemo };
        var source = batch.SourceName?.Value;
        var version = batch.SourceVersion?.Value;
        if (source is "forever-atlas-addon" or "forever-atlas-demo" or "alts-forever")
        {
            result["source"] = source;
            if (IsSourceVersion(version)) result["sourceVersion"] = version;
        }
        return result;
    }

    static bool IsSourceVersion(string? version)
    {
        if (version is not { Length: > 0 and <= 32 }) return false;
        try { return _sourceVersion.IsMatch(version); }
        catch (RegexMatchTimeoutException) { return false; }
    }

    async Task<JsonNode> OwnAddonInstall(CancellationToken cancellationToken)
    {
        var page = (await readModels.Materialized.GetInstances<AddonCompatibility>(0, MaxRows + 1).WaitAsync(cancellationToken)).ToArray();
        var reports = new JsonArray();
        foreach (var report in page.Take(MaxRows).Where(report => report.OwnInstallIssues is not null))
        {
            // Reconstruct the fixed guidance from allowlisted codes, not the stored display text.
            var issues = OwnInstallIssue.Describe(report.OwnInstallIssues?.Select(issue => issue.Code).ToArray()) ?? [];
            reports.Add(new JsonObject
            {
                ["scannedAt"] = report.ScannedAt,
                ["truncated"] = report.Truncated,
                ["issues"] = new JsonArray(issues.Select(issue => (JsonNode)new JsonObject
                {
                    ["code"] = issue.Code, ["en"] = issue.En, ["nb"] = issue.Nb
                }).ToArray())
            });
        }
        return new JsonObject { ["truncated"] = page.Length > MaxRows, ["reports"] = reports };
    }

    async Task<JsonNode> ObserverErrors(CancellationToken cancellationToken)
    {
        var page = (await readModels.Materialized.GetInstances<CharacterObserverErrors>(0, MaxRows + 1).WaitAsync(cancellationToken)).ToArray();
        var rows = new JsonArray();
        foreach (var entry in page.Take(MaxRows).Where(entry => entry.Snapshot.IsValid()))
        {
            rows.Add(new JsonObject
            {
                // This label is local to this check. It does not expose a name, id or account.
                ["character"] = $"character-{rows.Count + 1}",
                ["observedAt"] = entry.Snapshot.ObservedAt,
                ["failures"] = new JsonArray(entry.Snapshot.Rows.Select(failure => (JsonNode)new JsonObject
                {
                    ["observer"] = failure.Observer, ["message"] = failure.Message, ["count"] = failure.Count,
                    ["firstAt"] = failure.FirstAt, ["lastAt"] = failure.LastAt,
                    ["addonVersion"] = failure.AddonVersion, ["clientBuild"] = failure.ClientBuild
                }).ToArray())
            });
        }
        return new JsonObject
        {
            ["truncated"] = page.Length > MaxRows,
            ["meaning"] = "Historical Atlas observer failures may explain missing captures; a later capture may have succeeded.",
            ["characters"] = rows
        };
    }

    async Task<JsonNode> Connector(CancellationToken cancellationToken)
    {
        var timestamps = (await readModels.Current<ImportBatch>(batch => batch.ViaConnector == true).WaitAsync(cancellationToken))
            .Take(MaxReadRows + 1).Select(batch => (DateTimeOffset?)batch.ImportedAt).ToArray();
        return new JsonObject
        {
            ["lastImportedAt"] = timestamps.Length <= MaxReadRows ? timestamps.Max() : null,
            ["scanTruncated"] = timestamps.Length > MaxReadRows,
            ["meaning"] = "last connector import recorded; not live connection status"
        };
    }

    async Task<JsonNode> MarketSources(bool includeFreeText)
    {
        var sources = (await readModels.Current<SourceHealth>()).OrderByDescending(source => source.LastAttemptAt).Take(MaxRows).ToArray();
        return new JsonArray(sources.Select(source => (JsonNode)new JsonObject
        {
            ["provider"] = includeFreeText ? source.ProviderId.Value : null,
            ["isFixture"] = source.IsFixture,
            ["schemaVersion"] = includeFreeText ? source.SchemaVersion : null,
            ["lastAttemptAt"] = source.LastAttemptAt,
            ["lastSuccessAt"] = source.LastSuccessAt,
            ["lastDataAt"] = source.LastDataAt,
            ["lastFailureClass"] = includeFreeText ? source.LastFailureClass : null,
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
