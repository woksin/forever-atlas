using System.Text.Json;
using ForeverAtlas.Agenda.Lockouts.BossAttempts;
using ForeverAtlas.Connector;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Diagnostics.Redaction;
using ForeverAtlas.Settings.MacroLibrary;
using ForeverAtlas.Settings.SettingDrift;

try
{
    ProcessFailure.RegisterHandlers();
    return await RunConnector(args);
}
catch (Exception error)
{
    ProcessFailure.Write(error);
    return ProcessFailure.ExitCode;
}

static async Task<int> RunConnector(string[] commandLine)
{
    using var stopping = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; stopping.Cancel(); };
    var cancellationToken = stopping.Token;
    var command = commandLine;
    var config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas", "connector.json");
    var usesDefaultConfig = true;
    if (command is ["--config", var path, ..])
    {
        config = path;
        command = command[2..];
        usesDefaultConfig = false;
    }

    if (WtfBackupCommand.IsRequested(command))
        return await WtfBackupCommand.Run(command, config, cancellationToken);

    // Keep argument validation independent of file access.
    if (command is not (["status"] or ["discover"] or ["import", "--dry-run"] or ["import", "--dry-run", _] or ["play", _] or ["sync"] or ["watch"] or ["pause"] or ["resume"] or ["login", "enable" or "disable"] or ["finish-erasure-cleanup", _] or ["addons"] or ["addons", "--send" or "--send-errors" or "--send-loadout"] or ["screenshots", "--send"] or ["macros", "--send-library"] or ["settings", "--send-drift"] or ["doctor"] or ["backup-card"] or
        ["open-strip"] or ["export-diagnostics"] or ["write-recommendations", "--from", _] or ["write-agenda", "--from", _] or ["write-shopping", "--from", _] or ["write-raidprep", "--from", _] or ["write-sell", "--from", _] or
        ["write-sell-hints", "--from", _] or ["write-opportunity-checklist", "--from", _] or ["write-craft-queue", "--from", _] or ["write-also-on", "--from", _] or ["write-tooltip-prices", "--from", _] or ["write-farm-pace", "--from", _] or ["write-level-splits", "--from", _] or ["write-session-plan", "--from", _] or ["auctionator", "--dry-run" or "--shopping-lists", _] or ["write-route", "--from", _] or ["write-targets", "--from", _] or ["write-mail", "--from", _] or ["write-goals", "--from", _]))
    {
        ConnectorLog.Error("Usage: Connector [--config <file>] play <character-name>[#number] | status | discover | addons [--send | --send-errors | --send-loadout] | screenshots --send | macros --send-library | settings --send-drift | import --dry-run [source-number] | auctionator --dry-run <mapping-name> | auctionator --shopping-lists <mapping-name> | sync | watch | pause | resume | login enable/disable (default config only) | finish-erasure-cleanup <recorded-erasure-id> | doctor | backup-card | open-strip | export-diagnostics | write-recommendations --from <relative-json> | write-agenda --from <relative-json> | write-shopping --from <relative-json> | write-raidprep --from <relative-json> | write-sell --from <relative-json> | write-sell-hints --from <relative-json> | write-opportunity-checklist --from <relative-json> | write-craft-queue --from <relative-json> | write-also-on --from <relative-json> | write-tooltip-prices --from <relative-json> | write-farm-pace --from <relative-json> | write-level-splits --from <relative-json> | write-session-plan --from <relative-json> | write-route --from <relative-json> | write-mail --from <relative-json> | write-targets --from <relative-json> | write-goals --from <relative-json>");
        return 2;
    }

    var arguments = command;
    try
    {
        config = Path.GetFullPath(config);
        var background = new ConnectorBackground(config);
        if (arguments is ["login", var action])
        {
            await ConnectorBackground.ChangeLoginItem(config, usesDefaultConfig, action == "enable", cancellationToken);
            return 0;
        }
        if (arguments is ["pause" or "resume"])
        {
            await background.SetPaused(arguments[0] == "pause", cancellationToken);
            return 0;
        }
        var settings = await LoadSettings(config, arguments, cancellationToken);
        if (arguments is ["open-strip"]) return CompanionStrip.Open(settings);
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
                        var fileName = Path.GetFileName(sourcePath);
                        var note = fileName switch
                        {
                            "Syndicator.lua" or "BagSync.lua" => " (not a sync source; import it in the app under Settings)",
                            AuctionatorSource.FileName => " (unverified; sync requires an explicit Auctionator mapping)",
                            BossStatsSource.DbmFile or BossStatsSource.BigWigsFile or DetailsSource.FileName => " (candidate layout, unverified; sync requires an explicit character mapping)",
                            _ => string.Empty
                        };
                        Console.WriteLine($"  SavedVariables: {sourcePath}{note}");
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
                    ConnectorLog.Write($"Addon report sent: {addonReport.Addons.Length} addon folders.");
                    OwnAddonInstall.Print(addonReport.OwnInstallIssues ?? []);
                }
                else Console.WriteLine(JsonSerializer.Serialize(addonReport, ConnectorSettings.Json));
                break;
            case ["addons", "--send-errors"]:
                using (var errorApp = new AppClient(settings))
                {
                    var inventory = await AddonInventory.Scan(settings, cancellationToken);
                    var digest = await BugGrabberSource.Read(settings, inventory, cancellationToken);
                    await errorApp.ReportAddonErrors(digest, cancellationToken);
                    ConnectorLog.Write("Add-on error digest sent.");
                }
                break;
            case ["addons", "--send-loadout"]:
                using (var loadoutApp = new AppClient(settings))
                {
                    var loadout = await AddonLoadoutScan.Read(settings, cancellationToken);
                    await loadoutApp.ReportAddonLoadout(loadout, cancellationToken);
                    ConnectorLog.Write($"Add-on load-out sent: {loadout.Installed.Length} folders, {loadout.Characters.Count(list => list.ModifiedAt.HasValue)} readable character lists, {loadout.Characters.Sum(list => list.MalformedLines)} skipped lines.");
                }
                break;
            case ["macros", "--send-library"]:
                using (var macrosApp = new AppClient(settings))
                {
                    var library = await MacroLibraryScan.Read(settings, cancellationToken);
                    await macrosApp.ReportMacroLibrary(library, cancellationToken);
                    var unreadable = library.Readings.Count(reading => reading.Version.Status == MacroCacheStatus.Unreadable);
                    ConnectorLog.Write($"Macro library sent: {library.Readings.Length - unreadable} readable caches, {unreadable} unreadable.");
                }
                break;
            case ["settings", "--send-drift"]:
                using (var settingsApp = new AppClient(settings))
                {
                    var drift = await CharacterSettingScan.Read(settings, cancellationToken);
                    await settingsApp.ReportSettingDrift(drift, cancellationToken);
                    var cachesRead = drift.Characters.SelectMany(reading => new[] { reading.Bindings, reading.Settings }).OfType<CharacterSettingCache>().ToArray();
                    ConnectorLog.Write($"Character settings sent: {cachesRead.Length} readable caches, {cachesRead.Sum(cache => cache.SkippedLines)} skipped lines.");
                }
                break;
            case ["screenshots", "--send"]:
                using (var screenshotsApp = new AppClient(settings))
                {
                    var listing = ScreenshotListingScan.Read(settings, cancellationToken);
                    await screenshotsApp.ReportScreenshotListing(listing, cancellationToken);
                    ConnectorLog.Write($"Screenshot listing sent: {listing.Files.Length} names, {listing.Skipped} skipped entries.");
                }
                break;
            case ["write-recommendations", "--from", var input]:
                await caches.Write("recommendations", input, cancellationToken);
                ConnectorLog.Write("Recommendations written. Reload the game manually when convenient.");
                break;
            case ["write-agenda", "--from", var agendaInput]:
                await caches.Write("agenda", agendaInput, cancellationToken);
                ConnectorLog.Write("Agenda written. Reload the game manually when convenient.");
                break;
            case ["write-shopping", "--from", var shoppingInput]:
                await caches.Write("shopping", shoppingInput, cancellationToken);
                ConnectorLog.Write("Shopping list written. Reload the game manually when convenient.");
                break;
            case ["write-raidprep", "--from", var raidPrepInput]:
                await caches.Write("raidprep", raidPrepInput, cancellationToken);
                ConnectorLog.Write("Raid prep written. Reload the game manually when convenient.");
                break;
            case ["write-sell", "--from", var sellInput]:
                await caches.Write("sell", sellInput, cancellationToken);
                ConnectorLog.Write("Sell advice written. Reload the game manually when convenient.");
                break;
            case ["write-sell-hints", "--from", var sellHintsInput]:
                await caches.Write("sell-hints", sellHintsInput, cancellationToken);
                ConnectorLog.Write("Sell hints written. Reload the game manually when convenient.");
                break;
            case ["write-craft-queue", "--from", var craftQueueInput]:
                await caches.Write("craft-queue", craftQueueInput, cancellationToken);
                ConnectorLog.Write("Craft queue written. Reload the game manually and open Craft Queue in Forever Atlas.");
                break;
            case ["write-opportunity-checklist", "--from", var checklistInput]:
                await caches.Write("opportunity-checklist", checklistInput, cancellationToken);
                ConnectorLog.Write("Opportunity checklist written. Reload the game manually and open Shopping in Forever Atlas.");
                break;
            case ["write-also-on", "--from", var alsoOnInput]:
                await caches.Write("also-on", alsoOnInput, cancellationToken);
                ConnectorLog.Write("Alt holdings written. Reload the game manually when convenient.");
                break;
            case ["write-farm-pace" or "write-level-splits", "--from", var timingInput]:
                await caches.Write(arguments[0]["write-".Length..], timingInput, cancellationToken);
                ConnectorLog.Write("Farm pace written. Reload the game manually when convenient.");
                break;
            case ["write-session-plan", "--from", var sessionPlanInput]:
                await caches.Write("session-plan", sessionPlanInput, cancellationToken);
                ConnectorLog.Write("Session plan written. Reload the game manually and use /fatlas plan.");
                break;
            case ["write-tooltip-prices", "--from", var tooltipPricesInput]:
                await caches.Write("tooltip-prices", tooltipPricesInput, cancellationToken);
                ConnectorLog.Write("Tooltip prices written. Reload the game manually when convenient.");
                break;
            case ["write-route", "--from", var routeInput]:
                await caches.Write("route", routeInput, cancellationToken);
                ConnectorLog.Write("Route written. Reload the game manually and open Route in Forever Atlas.");
                break;
            case ["write-targets", "--from", var targetsInput]:
                await caches.Write("targets", targetsInput, cancellationToken);
                ConnectorLog.Write("Targets written. Reload the game manually when convenient.");
                break;
            case ["write-goals", "--from", var goalsInput]:
                await caches.Write("goals", goalsInput, cancellationToken);
                ConnectorLog.Write("Goals written. Reload the game manually and open Goals in Forever Atlas.");
                break;
            case ["write-mail", "--from", var mailInput]:
                await caches.Write("mail", mailInput, cancellationToken);
                ConnectorLog.Write("Mail plan written. Reload the game manually when convenient.");
                break;
            // ExportAudience: Private. The JSON is for the owner’s local Storage panel.
            case ["backup-card"]:
                Console.Error.WriteLine("Private export. Contains personal data. Keep it for your own use.");
                Console.WriteLine(JsonSerializer.Serialize(BackupCard.Read(settings, cancellationToken), ConnectorSettings.Json));
                break;
            case ["doctor"]:
                await background.Report(usesDefaultConfig, cancellationToken);
                var doctorResult = await ConnectorDoctor.Run(settings, cursorPath, cancellationToken);
                await ReportCacheWrites(settings, cursorPath, cancellationToken);
                ConnectorLog.Write(doctorResult == 0 ? "Doctor result: local checks passed." : "Doctor result: attention needed (see local checks above).");
                return doctorResult;
            case ["status"]:
                await background.Report(usesDefaultConfig, cancellationToken);
                return await Report(settings, cursorPath, arguments[0], cancellationToken);
            case ["export-diagnostics"]:
                return await Report(settings, cursorPath, arguments[0], cancellationToken);
            case ["import", "--dry-run"]:
            case ["import", "--dry-run", _]:
                var index = arguments.Length == 3 ? arguments[2] : settings.Sources.Length == 1 ? "1" : null;
                if (!int.TryParse(index, out var selected) || selected < 1 || selected > settings.Sources.Length)
                {
                    ConnectorLog.Error("Choose a 1-based configured source number.");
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
                    ConnectorLog.Report(new
                    {
                        format = preview.GetProperty("format").GetString(),
                        alreadyImported = preview.GetProperty("alreadyImported").GetBoolean(),
                        characterCount = preview.GetProperty("characters").GetArrayLength(),
                        hasNameConflicts = AppClient.HasConflicts(preview),
                        warningCount = preview.GetProperty("warnings").GetArrayLength()
                    });
                }
                break;
            case ["auctionator", var auctionatorAction, var mappingName]:
                var auctionator = settings.AuctionatorSources.FirstOrDefault(candidate => string.Equals(candidate.Name, mappingName, StringComparison.OrdinalIgnoreCase));
                if (auctionator is null)
                {
                    ConnectorLog.Error("Choose a configured Auctionator mapping by name.");
                    return 2;
                }
                if (auctionatorAction == "--shopping-lists")
                {
                    // Explicit private export for copying into the app, not a diagnostic or a sync operation.
                    try { Console.WriteLine(await auctionator.ExportShoppingLists(settings.WowRoots, cancellationToken)); }
                    catch (InvalidDataException)
                    {
                        ConnectorLog.Error("Could not export bounded shopping lists from this source. Choose its SavedVariables file in Forever Atlas to preview it directly.");
                        return 1;
                    }
                    break;
                }
                using (var app = new AppClient(settings))
                {
                    var snapshot = await Synchronization.Snapshot(auctionator.PathUnder(settings.WowRoots), cancellationToken);
                    var outcome = await app.ImportAuctionator(auctionator, snapshot, dryRun: true, cancellationToken);
                    ConnectorLog.Report(new
                    {
                        dryRun = true,
                        format = "unverified-0",
                        mapping = DiagnosticsRedaction.WithholdUntrustedText(),
                        region = DiagnosticsRedaction.WithholdUntrustedText(),
                        ruleset = DiagnosticsRedaction.WithholdUntrustedText(),
                        house = DiagnosticsRedaction.WithholdUntrustedText(),
                        wouldImport = new
                        {
                            markets = outcome.GetProperty("markets").GetInt32(),
                            items = outcome.GetProperty("items").GetInt32(),
                            itemsDatedByScanDay = outcome.GetProperty("itemsDatedByScanDay").GetInt32(),
                            itemsDatedByFileTime = outcome.GetProperty("itemsDatedByFileTime").GetInt32(),
                            rejectedRows = outcome.GetProperty("rejectedRows").GetInt32(),
                            skippedItemKeys = outcome.GetProperty("skippedItemKeys").GetInt32(),
                            unmappedMarkets = outcome.GetProperty("unmappedMarkets").GetInt32(),
                            schemaVersion = "unverified-0"
                        }
                    });
                }
                break;
            case ["play", var character]:
                using (var app = new AppClient(settings))
                    return await new PlayCaches(settings, cursorPath).Write(app, character, cancellationToken) ? 0 : 1;
            case ["finish-erasure-cleanup", var erasure]:
                await new CleanupReceiptStore(settings, config).FinishAfterOwnerVerification(erasure, cancellationToken);
                ConnectorLog.Write("Local cleanup receipt and key cleared. Pair this connector again before syncing another workspace.");
                break;
            case ["sync"]:
            case ["watch"]:
                var paired = await WorkspaceErasureCleanup.ForCleanupReceipt(settings, config, cancellationToken);
                using (var app = new AppClient(paired))
                    await new Synchronization(settings, cursorPath, app, new WorkspaceErasureCleanup(settings, config, app))
                        .Watch(cancellationToken, arguments[0] == "watch" ? background : null);
                break;
        }
        return 0;
    }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested) { return 0; }
    catch (Exception error) when (error is ReadableCleanupCredentialConfig or CleanupFailed or CleanupCheckUnavailable or BackgroundCommandError)
    {
        ConnectorLog.Error(error.Message);
        return 1;
    }
    catch (Exception error) when (Errors.IsExpected(error))
    {
        ConnectorLog.Error("Connector could not complete the operation. Check the local pairing, allowed paths, file size, encoding and app status.");
        return 1;
    }
}

static async Task<ConnectorSettings> LoadSettings(string config, string[] arguments, CancellationToken cancellationToken)
{
    if (arguments is ["watch"]) LoginPathPolicy.Verify(config, requireUserOwner: true);
    LocalFiles.VerifyNoLinks(config);
    return arguments is ["discover"] && !File.Exists(config) ? new ConnectorSettings() : await ConnectorSettings.Load(config, cancellationToken);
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
        var bossStats = settings.BossStatsSources.Select(source =>
            SourceStatus(() => source.Resolve(settings.WowRoots).Path,
                path => paired ? Synchronization.BossStatsKey(settings, source, path) : null, cursor, BossAttemptLimits.MaxFileBytes)).ToArray();
        var details = settings.DetailsSources.Select(source =>
            SourceStatus(() => source.Resolve(settings.WowRoots).Path,
                path => paired ? Synchronization.DetailsKey(settings, source, path) : null, cursor, DetailsSource.MaxFileBytes)).ToArray();
        var allSources = sources.Concat(auctionator).Concat(bossStats).Concat(details).ToArray();
        // ExportAudience: Shareable. Review the aggregate JSON in the terminal before forwarding.
        if (command == "export-diagnostics")
        {
            ConnectorLog.Report(new { schema = 1, pairedLocally = paired, sources = allSources.Length,
                readableSources = allSources.Count(source => source.available), sourcesWithSuccessfulSync = allSources.Count(source => source.lastSync.HasValue) });
        }
        else
        {
            ConnectorLog.Write($"Local pairing: {(paired ? "configured" : "missing or invalid")}; sources: {allSources.Length}.");
            for (var index = 0; index < sources.Length; index++)
            {
                ConnectorLog.Write($"Source {index + 1}: {DescribeStatus(sources[index], "sync")}.");
                sources[index].drift?.Write($"Source {index + 1}");
            }
            for (var index = 0; index < auctionator.Length; index++)
                ConnectorLog.Write($"Auctionator {index + 1} (unverified-0): {DescribeStatus(auctionator[index], "processed")}.");
            for (var index = 0; index < bossStats.Length; index++)
                ConnectorLog.Write($"Boss-mod source {index + 1} (candidate layout): {DescribeStatus(bossStats[index], "processed")}.");
            for (var index = 0; index < details.Length; index++)
                ConnectorLog.Write($"Details! source {index + 1} (candidate layout): {DescribeStatus(details[index], "processed")}.");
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
        ConnectorLog.Write($"Cache {name}: last write: {lastWrite}.");
    }
}

static string DescribeStatus((bool available, DateTimeOffset? lastSync, ConnectorAdapterDrift? drift) status, string operation) =>
    $"{(status.available ? "available" : "unavailable")}; last {operation}: {status.lastSync?.ToString("O") ?? "never"}";

static (bool available, DateTimeOffset? lastSync, ConnectorAdapterDrift? drift) SourceStatus(Func<string> sourcePath, Func<string, string?> keyFor,
    Dictionary<string, CursorEntry> cursor, int limit = LocalFiles.SnapshotLimit)
{
    try
    {
        var file = new FileInfo(sourcePath());
        var available = file.Exists && file.Length <= limit;
        var entry = keyFor(file.FullName) is { } key ? cursor.GetValueOrDefault(key) : null;
        return (available, entry?.SyncedAt, entry?.Drift);
    }
    catch (Exception error) when (Errors.IsExpected(error)) { return (false, null, null); }
}
