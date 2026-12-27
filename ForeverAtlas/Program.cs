using System.Reflection;
using Cratis.Arc;
using ForeverAtlas;
using ForeverAtlas.Collections.Catalog.Coverage;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Opportunities.Planning;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Market.Prices.History;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Forecasting;
using ForeverAtlas.Advisor;
using ForeverAtlas.Diagnostics.Crashes;
using ForeverAtlas.Diagnostics.Crashes.Capture;
using ForeverAtlas.Diagnostics.Bundle.Download;
using ForeverAtlas.Diagnostics.Bundle.Logging;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Settings.Blizzard;
using ForeverAtlas.Settings.Blizzard.Probing;
using ForeverAtlas.Settings.Blizzard.Profile;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.LootRules;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.NightPicker;
using ForeverAtlas.Groups.Splits.Seats;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

try
{
    ProcessFailure.RegisterHandlers();
    await RunApplication(args);
    return 0;
}
catch (Exception error)
{
    ProcessFailure.Write(error);
    return ProcessFailure.ExitCode;
}

static async Task RunApplication(string[] commandLine)
{
    const string defaultLocalUrl = "http://localhost:5000";
    var builder = WebApplication.CreateBuilder(commandLine);
    var lanAccess = LanAccess.Read(builder.Configuration);
    if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) &&
        (lanAccess is null || !builder.Configuration.GetSection("Kestrel:Endpoints").Exists()))
        builder.WebHost.UseUrls(defaultLocalUrl);
    builder.Services.AddSingleton<LocalSession>();
    builder.Services.AddSingleton<SupportLog>();
    builder.Services.AddSingleton<ILoggerProvider>(services => services.GetRequiredService<SupportLog>());
    builder.AddServiceDefaults();
    builder.AddAdvisor();
    builder.Services.AddSingleton<BlizzardConfiguration>();
    builder.Services.AddSingleton<BlizzardClient>();
    builder.Services.AddSingleton<BlizzardProbe>();
    builder.Services.AddSingleton<ProfileSecrets>();
    builder.Services.AddSingleton<ProfileFlow>();
    builder.Services.AddScoped<ProfileApi>();
    builder.Services.AddScoped<ForeverAtlas.Diagnostics.DiagnosticsSnapshot>();
    builder.Services.AddScoped<BundleContents>();
    builder.Services.TryAddSingleton(TimeProvider.System);
    builder.Services.AddSingleton<AccountSnapshots>();
    builder.Services.AddSingleton(services => new DevicePairing(lanAccess, services.GetRequiredService<TimeProvider>(),
        services.GetRequiredService<ILogger<DevicePairing>>()));
    builder.Services.AddSingleton<CrashReportStore>();
    builder.Services.AddHostedService<CrashReportRetention>();
    builder.Services.AddSingleton<PlayersMetStore>();
    builder.Services.AddHostedService<PlayersMetRetention>();
    builder.Services.AddSingleton<GroupMembersStore>();
    builder.Services.AddHostedService<GroupMembersRetention>();
    builder.Services.AddScoped<IGroupMemberReferences, OpenSplitMemberReferences>();
    builder.Services.AddScoped<IGroupMemberReferences, ActiveLootRulesMembers>();
    builder.Services.AddScoped<IGroupMemberReferences, OpenSupplyDriveMembers>();
    builder.Services.AddScoped<IGroupMemberReferences, OpenRaidNightPollMembers>();
    builder.Services.AddSingleton<LootRulesPrivate>();
    builder.Services.AddSingleton<CouncilProfileChanges>();
    builder.Services.AddSingleton<ProfileStore>();
    builder.Services.AddHostedService<CouncilProfileRetention>();
    builder.Services.AddScoped<IGroupMemberReferences, ActiveCouncilMembers>();
    builder.Services.AddHostedService<ErasureWorker>();
    builder.Services.AddHostedService<ForeverAtlas.Workspaces.Workspace.Backup.WorkspaceBackupCatalogCheck>();
    builder.Services.AddSingleton<WorkspaceBackups>();
    builder.Services.AddHostedService<WorkspaceBackupWorker>();
    builder.Services.AddSingleton<OwnerCode>();
    builder.Services.AddSingleton<ErasureRequestGate>();
    builder.Services.AddSingleton(ConnectorErasureCredentials.FromConfiguration(builder.Configuration));
    builder.Services.AddScoped<SourceIndexStore>();
    builder.Services.AddScoped<RetiredSources>();
    builder.Services.AddScoped<ErasureApi>();
    builder.Services.AddScoped<ConnectorErasureApi>();
    builder.Services.AddScoped<ErasureJournal>();
    builder.Services.AddScoped<ErasurePlan>();
    builder.Services.AddScoped<ErasureStores>();
    builder.Services.AddScoped<ErasureJob>();
    builder.Services.AddMarket(builder.Configuration);
    builder.Services.TryAddTransient<IVendorPriceLookup, ObservedVendorPriceLookup>();
    builder.Services.Configure<AddonOptions>(builder.Configuration.GetSection(AddonOptions.Section));
    builder.Services.AddTransient<MarketPriceHistorySource>();
    builder.Services.AddTransient<IPriceHistorySource, ForecastPriceHistorySource>();
    builder.Services.AddContentForecastingFixtures();
    builder.Services.TryAddTransient<ICollectibleCatalogProvider, FixtureCollectibleCatalog>();
    builder.Services.TryAddTransient<ICollectionBlockSource, ManualBlockSource>();
    builder.AddCratis();

    // Keep route skipping paired with CratisProxiesSegmentsToSkip in the project file.
    builder.Services.PostConfigure<ArcOptions>(o => o.GeneratedApis.SegmentsToSkipForRoute = "ForeverAtlas".Split('.').Length);

    // Do not log HTTP header names, values, paths, queries or bodies, even if HTTP logging middleware is added.
    builder.Services.AddHttpLogging(options => options.LoggingFields = HttpLoggingFields.None);
    // Activities bypass ILogger and can contain raw request/Chronicle attributes. Do not sample or export them.
    builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.SetSampler(new AlwaysOffSampler()));
    builder.Services.Replace(ServiceDescriptor.Singleton<ILoggerFactory>(services => new RedactingLoggerFactory(new LoggerFactory(
        services.GetServices<ILoggerProvider>(), services.GetRequiredService<IOptionsMonitor<LoggerFilterOptions>>(),
        services.GetRequiredService<IOptions<LoggerFactoryOptions>>()))));

    builder.Services.AddControllers();
    builder.Services.AddMvc();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options => options.AddConcepts());

    await using var app = builder.Build();
    if (lanAccess is { } configuredLan && configuredLan.SharesLoopbackPort(builder.Configuration, defaultLocalUrl))
    {
        ReviewedDiagnostic.Log(app.Logger, LogLevel.Critical, $"The loopback listener uses LAN port {configuredLan.Port}. Configure distinct ports for loopback and LAN access.");
        throw new InvalidOperationException("The loopback and LAN listeners must use distinct ports.");
    }

    app.UseMiddleware<CrashCaptureMiddleware>();
    app.UseRouting();
    app.UseWebSockets();
    app.UseMiddleware<LoopbackBoundary>();
    app.MapAtlasEndpoints();
    // Before the command endpoints, so an import request is refused before its body is read.
    app.Use(WorkspaceImportBoundary.Invoke);
    app.Use(ImportUploadBoundary.Invoke);

    app.UseDefaultFiles();
    app.UseStaticFiles(ShellCaching.Options);

    app.UseMiddleware<LiveQueryStart>();
    app.UseCratis();

    app.UseSwagger();
    app.UseSwaggerUI();

    // Read the existing store before the HTTP listener, app workers and Chronicle artifact registration start.
    var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    var backups = app.Services.GetRequiredService<WorkspaceBackups>();
    bool checkpoint;
    using (var startupBudget = new CancellationTokenSource(ChronicleStart.CaptureLimit))
        checkpoint = !string.IsNullOrWhiteSpace(version) && await backups.CheckStartup(version, startupBudget.Token);

    await app.StartAsync();
    if (checkpoint)
    {
        using var checkpointBudget = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await backups.CommitStartup(version!, checkpointBudget.Token);
    }
    await app.WaitForShutdownAsync();
}
