using Cratis.Arc;
using ForeverAtlas;
using ForeverAtlas.Collections.Catalog.Coverage;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Opportunities.Planning;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Market.Prices.History;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Forecasting;
using ForeverAtlas.Advisor;
using ForeverAtlas.Diagnostics.Crashes;
using ForeverAtlas.Diagnostics.Crashes.Capture;
using ForeverAtlas.Diagnostics.Bundle.Download;
using ForeverAtlas.Diagnostics.Bundle.Logging;
using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.PlayersMet;
using Microsoft.Extensions.DependencyInjection.Extensions;

var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"])) builder.WebHost.UseUrls("http://localhost:5000");
builder.Services.AddSingleton<LocalSession>();
builder.Services.AddSingleton<SupportLog>();
builder.Services.AddSingleton<ILoggerProvider>(services => services.GetRequiredService<SupportLog>());
builder.AddServiceDefaults();
builder.AddAdvisor();
builder.Services.AddScoped<ForeverAtlas.Diagnostics.DiagnosticsSnapshot>();
builder.Services.AddScoped<BundleContents>();
builder.Services.TryAddSingleton(TimeProvider.System);
var lanAccess = LanAccess.Read(builder.Configuration);
builder.Services.AddSingleton(services => new DevicePairing(lanAccess, services.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton<CrashReportStore>();
builder.Services.AddHostedService<CrashReportRetention>();
builder.Services.AddSingleton<PlayersMetStore>();
builder.Services.AddHostedService<PlayersMetRetention>();
builder.Services.AddMarket(builder.Configuration);
builder.Services.TryAddTransient<IVendorPriceLookup, ObservedVendorPriceLookup>();
builder.Services.Configure<AddonOptions>(builder.Configuration.GetSection(AddonOptions.Section));
builder.Services.AddTransient<MarketPriceHistorySource>();
builder.Services.AddTransient<IPriceHistorySource, ForecastPriceHistorySource>();
builder.Services.AddContentForecastingFixtures();
builder.Services.TryAddTransient<ICollectibleCatalogProvider, FixtureCollectibleCatalog>();
builder.Services.TryAddTransient<ICollectionBlockSource, ManualBlockSource>();
builder.AddCratis(
    configureArcBuilder: arcBuilder => arcBuilder.WithEntityFrameworkCore(options => options.ConnectionString =
        builder.Configuration.GetConnectionString("Cratis")!));

// Keep route skipping paired with CratisProxiesSegmentsToSkip in the project file.
builder.Services.PostConfigure<ArcOptions>(o => o.GeneratedApis.SegmentsToSkipForRoute = "ForeverAtlas".Split('.').Length);

builder.Services.AddControllers();
builder.Services.AddMvc();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.AddConcepts());

var app = builder.Build();

app.UseMiddleware<CrashCaptureMiddleware>();
app.UseRouting();
app.UseWebSockets();
app.UseMiddleware<LoopbackBoundary>();
app.MapAdvisor();
// Before the command endpoints, so an import request is refused before its body is read.
app.Use(WorkspaceImportBoundary.Invoke);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.UseCratis();

app.UseSwagger();
app.UseSwaggerUI();
app.MapDefaultEndpoints();
app.MapPairing();
app.MapFallbackToFile("/index.html").WithMetadata(new PairingShell());

await app.RunAsync();
