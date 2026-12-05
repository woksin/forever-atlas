using System.Text.Json;
using ForeverAtlas.Connector;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) => { args.Cancel = true; stopping.Cancel(); };
var cancellationToken = stopping.Token;
var command = args;
var config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas", "connector.json");
if (command is ["--config", var path, ..])
{
    config = path;
    command = command[2..];
}

if (WtfBackupCommand.IsRequested(command))
    return await WtfBackupCommand.Run(command, config, cancellationToken);

// Keep argument validation independent of file access.
if (command is not (["status"] or ["discover"] or ["import", "--dry-run"] or ["import", "--dry-run", _] or ["sync"] or ["addons"] or ["addons", "--send"] or ["doctor"] or ["backup-card"] or
    ["export-diagnostics"] or ["write-recommendations", "--from", _] or ["write-agenda", "--from", _] or ["write-shopping", "--from", _] or ["write-raidprep", "--from", _] or ["write-sell", "--from", _] or
    ["write-sell-hints", "--from", _] or ["write-opportunity-checklist", "--from", _] or ["write-also-on", "--from", _] or ["auctionator", "--dry-run", _] or ["write-route", "--from", _] or ["write-targets", "--from", _] or ["write-mail", "--from", _] or ["write-goals", "--from", _]))
{
    Console.Error.WriteLine("Usage: Connector [--config <file>] status | discover | addons [--send] | import --dry-run [source-number] | auctionator --dry-run <mapping-name> | sync | doctor | backup-card | export-diagnostics | write-recommendations --from <relative-json> | write-agenda --from <relative-json> | write-shopping --from <relative-json> | write-raidprep --from <relative-json> | write-sell --from <relative-json> | write-sell-hints --from <relative-json> | write-opportunity-checklist --from <relative-json> | write-also-on --from <relative-json> | write-route --from <relative-json> | write-mail --from <relative-json> | write-targets --from <relative-json> | write-goals --from <relative-json>");
    return 2;
}

var arguments = command;
try
{
    config = Path.GetFullPath(config);
    LocalFiles.VerifyNoLinks(config);
    var settings = arguments is ["discover"] && !File.Exists(config) ? new ConnectorSettings() : await ConnectorSettings.Load(config, cancellationToken);
    var cursorPath = config + ".cursor";
    var caches = new GeneratedCaches(settings, cursorPath);
    switch (arguments)
    {
        case ["discover"]:
            await foreach (var install in Discovery.Find(settings.WowRoots, cancellationToken))
            {
                Console.WriteLine(install.Install);
                foreach (var account in install.Accounts) Console.WriteLine($"  Account: {account}");
                foreach (var sourcePath in install.Sources)
                {
                    Console.WriteLine(Path.GetFileName(sourcePath) is "Syndicator.lua" or "BagSync.lua"
                        ? $"  SavedVariables: {sourcePath} (not a sync source; import it in the app under Settings)"
                        : Path.GetFileName(sourcePath) == AuctionatorSource.FileName
                            ? $"  SavedVariables: {sourcePath} (unverified; sync requires an explicit Auctionator mapping)"
                            : $"  SavedVariables: {sourcePath}");
                }
                foreach (var addon in install.Addons) Console.WriteLine($"  {addon.Name}: {addon.Version ?? "unknown version"} ({addon.Compatibility})");
            }
            break;
        case ["addons"]:
        case ["addons", "--send"]:
            var addonReport = await AddonInventory.Scan(settings, cancellationToken);
            if (arguments.Length == 2)
            {
                using var addonApp = new AppClient(settings);
                await addonApp.ReportAddons(addonReport, cancellationToken);
                Console.WriteLine($"Addon report sent: {addonReport.Addons.Length} addon folders.");
                OwnAddonInstall.Print(addonReport.OwnInstallIssues ?? []);
            }
            else Console.WriteLine(JsonSerializer.Serialize(addonReport, ConnectorSettings.Json));
            break;
        case ["write-recommendations", "--from", var input]:
            await caches.Write("recommendations", input, cancellationToken);
            Console.WriteLine("Recommendations written. Reload the game manually when convenient.");
            break;
        case ["write-agenda", "--from", var agendaInput]:
            await caches.Write("agenda", agendaInput, cancellationToken);
            Console.WriteLine("Agenda written. Reload the game manually when convenient.");
            break;
        case ["write-shopping", "--from", var shoppingInput]:
            await caches.Write("shopping", shoppingInput, cancellationToken);
            Console.WriteLine("Shopping list written. Reload the game manually when convenient.");
            break;
        case ["write-raidprep", "--from", var raidPrepInput]:
            await caches.Write("raidprep", raidPrepInput, cancellationToken);
            Console.WriteLine("Raid prep written. Reload the game manually when convenient.");
            break;
        case ["write-sell", "--from", var sellInput]:
            await caches.Write("sell", sellInput, cancellationToken);
            Console.WriteLine("Sell advice written. Reload the game manually when convenient.");
            break;
        case ["write-sell-hints", "--from", var sellHintsInput]:
            await caches.Write("sell-hints", sellHintsInput, cancellationToken);
            Console.WriteLine("Sell hints written. Reload the game manually when convenient.");
            break;
        case ["write-opportunity-checklist", "--from", var checklistInput]:
            await caches.Write("opportunity-checklist", checklistInput, cancellationToken);
            Console.WriteLine("Opportunity checklist written. Reload the game manually and open Shopping in Forever Atlas.");
            break;
        case ["write-also-on", "--from", var alsoOnInput]:
            await caches.Write("also-on", alsoOnInput, cancellationToken);
            Console.WriteLine("Alt holdings written. Reload the game manually when convenient.");
            break;
        case ["write-route", "--from", var routeInput]:
            await caches.Write("route", routeInput, cancellationToken);
            Console.WriteLine("Route written. Reload the game manually and open Route in Forever Atlas.");
            break;
        case ["write-targets", "--from", var targetsInput]:
            await caches.Write("targets", targetsInput, cancellationToken);
            Console.WriteLine("Targets written. Reload the game manually when convenient.");
            break;
        case ["write-goals", "--from", var goalsInput]:
            await caches.Write("goals", goalsInput, cancellationToken);
            Console.WriteLine("Goals written. Reload the game manually and open Goals in Forever Atlas.");
            break;
        case ["write-mail", "--from", var mailInput]:
            await caches.Write("mail", mailInput, cancellationToken);
            Console.WriteLine("Mail plan written. Reload the game manually when convenient.");
            break;
        // ExportAudience: Private. The JSON is for the owner’s local Storage panel.
        case ["backup-card"]:
            Console.Error.WriteLine("Private export. Contains personal data. Keep it for your own use.");
            Console.WriteLine(JsonSerializer.Serialize(BackupCard.Read(settings, cancellationToken), ConnectorSettings.Json));
            break;
        case ["doctor"]:
            var doctorResult = await ConnectorDoctor.Run(settings, cursorPath, cancellationToken);
            await ReportCacheWrites(settings, cursorPath, cancellationToken);
            return doctorResult;
        case ["status"]:
        case ["export-diagnostics"]:
            return await Report(settings, cursorPath, arguments[0], cancellationToken);
        case ["import", "--dry-run"]:
        case ["import", "--dry-run", _]:
            var index = arguments.Length == 3 ? arguments[2] : settings.Sources.Length == 1 ? "1" : null;
            if (!int.TryParse(index, out var selected) || selected < 1 || selected > settings.Sources.Length)
            {
                Console.Error.WriteLine("Choose a 1-based configured source number.");
                return 2;
            }
            var source = settings.Sources[selected - 1];
            using (var app = new AppClient(settings))
            {
                var snapshot = await Synchronization.Snapshot(settings.SourcePath(source), cancellationToken);
                if (await app.CheckLayout(snapshot.Text, source, report: false, cancellationToken) is { } drift)
                {
                    drift.Write($"Source {selected}");
                    await app.WriteClientChangeNotices(cancellationToken);
                    return 1;
                }
                var preview = await app.Preview(snapshot.Text, source.AccountToken, cancellationToken);
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    format = preview.GetProperty("format").GetString(),
                    alreadyImported = preview.GetProperty("alreadyImported").GetBoolean(),
                    characterCount = preview.GetProperty("characters").GetArrayLength(),
                    hasNameConflicts = AppClient.HasConflicts(preview),
                    warningCount = preview.GetProperty("warnings").GetArrayLength()
                }, ConnectorSettings.Json));
            }
            break;
        case ["auctionator", "--dry-run", var mappingName]:
            var auctionator = settings.AuctionatorSources.FirstOrDefault(candidate => string.Equals(candidate.Name, mappingName, StringComparison.OrdinalIgnoreCase));
            if (auctionator is null)
            {
                Console.Error.WriteLine("Choose a configured Auctionator mapping by name.");
                return 2;
            }
            using (var app = new AppClient(settings))
            {
                var snapshot = await Synchronization.Snapshot(auctionator.PathUnder(settings.WowRoots), cancellationToken);
                var outcome = await app.ImportAuctionator(auctionator, snapshot, dryRun: true, cancellationToken);
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    dryRun = true,
                    format = "unverified-0",
                    mapping = auctionator.Name,
                    auctionator.Region,
                    auctionator.Ruleset,
                    auctionator.House,
                    wouldImport = outcome
                }, ConnectorSettings.Json));
            }
            break;
        case ["sync"]:
            using (var app = new AppClient(settings)) await new Synchronization(settings, cursorPath, app).Watch(cancellationToken);
            break;
    }
    return 0;
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested) { return 0; }
catch (Exception error) when (Errors.IsExpected(error))
{
    Console.Error.WriteLine("Connector could not complete the operation. Check the local pairing, allowed paths, file size, encoding and app status.");
    return 1;
}

static async Task<int> Report(ConnectorSettings settings, string cursorPath, string command, CancellationToken cancellationToken)
{
    var cursor = await Synchronization.LoadCursor(cursorPath, cancellationToken);
    var paired = true;
    AppClient? client = null;
    try { client = new AppClient(settings); }
    catch (InvalidDataException) { paired = false; }
    using (client)
    {
        var sync = client is null ? null : new Synchronization(settings, cursorPath, client);
        var sources = settings.Sources.Select(source =>
            SourceStatus(() => settings.SourcePath(source), _ => sync?.Key(source), cursor)).ToArray();
        var auctionator = settings.AuctionatorSources.Select(source =>
            SourceStatus(() => source.PathUnder(settings.WowRoots), path => sync?.AuctionatorKey(source, path), cursor)).ToArray();
        var allSources = sources.Concat(auctionator).ToArray();
        // ExportAudience: Shareable. Review the aggregate JSON in the terminal before forwarding.
        if (command == "export-diagnostics")
        {
            Console.WriteLine(JsonSerializer.Serialize(new { schema = 1, pairedLocally = paired, sources = allSources.Length,
                readableSources = allSources.Count(source => source.available), sourcesWithSuccessfulSync = allSources.Count(source => source.lastSync.HasValue) }, ConnectorSettings.Json));
        }
        else
        {
            Console.WriteLine($"Local pairing: {(paired ? "configured" : "missing or invalid")}; sources: {allSources.Length}.");
            for (var index = 0; index < sources.Length; index++)
            {
                Console.WriteLine($"Source {index + 1}: {DescribeStatus(sources[index], "sync")}.");
                sources[index].drift?.Write($"Source {index + 1}");
            }
            for (var index = 0; index < auctionator.Length; index++)
                Console.WriteLine($"Auctionator {settings.AuctionatorSources[index].Name} (unverified-0): {DescribeStatus(auctionator[index], "processed")}.");
            if (client is not null) await client.WriteClientChangeNotices(cancellationToken);
            await ReportCacheWrites(settings, cursorPath, cancellationToken);
        }
        return 0;
    }
}

static async Task ReportCacheWrites(ConnectorSettings settings, string cursorPath, CancellationToken cancellationToken)
{
    foreach (var name in GeneratedCaches.Names)
    {
        var lastWrite = await CacheWriteCursor.LastWrite(settings, cursorPath, name, cancellationToken);
        Console.WriteLine($"Cache {name}: last write: {lastWrite}.");
    }
}

static string DescribeStatus((bool available, DateTimeOffset? lastSync, ConnectorAdapterDrift? drift) status, string operation) =>
    $"{(status.available ? "available" : "unavailable")}; last {operation}: {status.lastSync?.ToString("O") ?? "never"}";

static (bool available, DateTimeOffset? lastSync, ConnectorAdapterDrift? drift) SourceStatus(Func<string> sourcePath, Func<string, string?> keyFor,
    Dictionary<string, CursorEntry> cursor)
{
    try
    {
        var file = new FileInfo(sourcePath());
        var available = file.Exists && file.Length <= LocalFiles.SnapshotLimit;
        var entry = keyFor(file.FullName) is { } key ? cursor.GetValueOrDefault(key) : null;
        return (available, entry?.SyncedAt, entry?.Drift);
    }
    catch (Exception error) when (Errors.IsExpected(error)) { return (false, null, null); }
}
