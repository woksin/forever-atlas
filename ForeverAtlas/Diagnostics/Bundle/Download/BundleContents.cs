using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using ForeverAtlas.Diagnostics.Bundle.Logging;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Settings.Addons.Report;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Settings.Storage.Overview;
using ForeverAtlas.Settings.SetupVault;

namespace ForeverAtlas.Diagnostics.Bundle.Download;

/// <summary>Projects support-only facts. Do not feed the broader health view, request payloads or records into the archive.</summary>
internal sealed class BundleContents(IReadModels readModels, IConfiguration configuration, MarketAnalyticsStore analytics, SupportLog log, TimeProvider clock)
{
    const int MaxRows = 50;
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    // The section allowlist excludes the addon setup vault; addons.json is installation health only.
    internal async Task<Dictionary<string, string>> Read(CancellationToken cancellationToken) => new(StringComparer.Ordinal)
    {
        ["app.json"] = Json(new
        {
            version = typeof(BundleContents).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? typeof(BundleContents).Assembly.GetName().Version?.ToString(),
            os = new { platform = OsFamily(), version = Environment.OSVersion.Version.ToString() },
            runtime = RuntimeInformation.FrameworkDescription,
            architecture = RuntimeInformation.OSArchitecture.ToString(),
            generatedAt = clock.GetUtcNow(),
            redactionRulesetVersion = DiagnosticsRedaction.RulesetVersion,
        }),
        ["config.json"] = Json(Config()),
        ["recent-logs.txt"] = $"Up to {SupportLog.Capacity} warnings and errors from this app process. Message text and details are withheld.\n" +
            string.Join('\n', log.Read()),
        ["addons.json"] = await ReadSection(Addons, cancellationToken),
        ["observer-errors.json"] = await ReadSection(ObserverErrors, cancellationToken),
        ["database-sizes.json"] = await ReadSection(() => Task.FromResult(DatabaseSizes()), cancellationToken),
    };

    static string OsFamily() => OperatingSystem.IsMacOS() ? "macOS" :
        OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsLinux() ? "Linux" : Environment.OSVersion.Platform.ToString();

    object Config() => new
    {
        // Never enumerate configuration keys. Both keys and values may contain data or secrets.
        addonTargetInterface = int.TryParse(configuration["Addons:TargetInterface"], out var target) ? (int?)target : null,
        exposesHealthChecks = bool.TryParse(configuration["HealthChecks:Expose"], out var expose) && expose,
        chronicle = ConfiguredValue("Cratis:Chronicle:ConnectionString"),
        readModels = ConfiguredValue("ConnectionStrings:Cratis"),
        marketDatabase = ConfiguredValue("ConnectionStrings:Market"),
        chronicleDatabasePath = ConfiguredValue("Storage:ChronicleDatabasePath"),
        mcpGrant = ConfiguredValue("Advisor:Mcp:Token"),
    };

    string? ConfiguredValue(string key) => string.IsNullOrEmpty(configuration[key]) ? null : DiagnosticsRedaction.Redacted;

    async Task<object> Addons()
    {
        var reports = (await readModels.Materialized.GetInstances<AddonCompatibility>(0, MaxRows + 1)).ToArray();
        var addons = reports.Take(MaxRows).SelectMany(report => report.Addons.Take(AddonReportSanitizer.MaximumAddons)).ToArray();
        // Derive all emitted names from the shipped catalog. Unknown folders/TOC values may contain private data.
        var names = addons.Select(addon => AddonCatalog.Find(addon.Folder)?.Name).ToArray();
        return new
        {
            status = reports.Length == 0 ? "notReported" : "reported",
            truncated = reports.Length > MaxRows || reports.Any(report => report.Truncated),
            knownAddons = names.OfType<string>().Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
            unknownAddonEntries = names.Count(name => name is null),
            differentInterfaceEntries = addons.Count(addon => addon.InterfaceMatch == InterfaceMatch.Different),
        };
    }

    async Task<object> ObserverErrors()
    {
        var reports = (await readModels.Materialized.GetInstances<CharacterObserverErrors>(0, MaxRows + 1)).ToArray();
        var failures = reports.Take(MaxRows).Where(report => report.Snapshot.IsValid()).SelectMany(report => report.Snapshot.Rows);
        return new
        {
            status = reports.Length == 0 ? "notReported" : "reported",
            truncated = reports.Length > MaxRows,
            // Validation admits only built-in observer names. Do not include messages, identities or row timestamps.
            recordedFailures = failures.GroupBy(failure => failure.Observer, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new { observer = group.Key, count = group.Sum(failure => (long)failure.Count) }).ToArray(),
        };
    }

    object DatabaseSizes() => StorageOverview.MeasureStoreFiles(configuration, analytics, out _).Select(store => new
    {
        role = store.IsAnalytical ? "marketAnalytics" : store.IsReadModel ? "readModels" : "chronicle",
        bytes = store.Bytes,
    }).ToArray();

    static async Task<string> ReadSection(Func<Task<object>> read, CancellationToken cancellationToken)
    {
        try { return Json(await read().WaitAsync(cancellationToken)); }
        catch (Exception error) when (error is not OperationCanceledException) { return Json(new { status = "unavailable" }); }
    }

    static string Json(object value)
    {
        var section = JsonSerializer.SerializeToElement(value, _json);
        if (AddonSetupDetails.ContainsPrivateField(section)) return JsonSerializer.Serialize(new { status = "unavailable" }, _json);
        return DiagnosticsRedaction.Redact(JsonNode.Parse(section.GetRawText()), [])!.ToJsonString(_json);
    }
}
