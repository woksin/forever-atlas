using System.Reflection;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Queries;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Advisor;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Mcp.Proposals.Inbox;
using ForeverAtlas.Exporting;
using GoldCoachView = ForeverAtlas.Economy.Coach.GoldCoach;
using ForeverAtlas.Security;
using ForeverAtlas.Security.Pairing;
using ForeverAtlas.Settings.Storage.Backups;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Exporting.Limits;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.AspNetCore;

namespace ForeverAtlas.Specs.Security;

public class when_discovering_export_endpoints : Specification
{
    static readonly string[] _exportTerms = ["export", "download", "snapshot", "checklist", "backup"];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_require_an_audience_or_a_reasoned_exemption(bool mcpEnabled)
    {
        var assembly = typeof(AtlasEndpoints).Assembly;
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = assembly.GetName().Name,
            EnvironmentName = Environments.Production
        });
        builder.Configuration["Advisor:Mcp:WorkspaceId"] = mcpEnabled ? Guid.NewGuid().ToString() : "";
        builder.Configuration["Advisor:Mcp:Token"] = Convert.ToHexString(Enumerable.Range(0, 32).Select(value => (byte)(value * 17 % 256)).ToArray());
        builder.Configuration["Advisor:Mcp:ExpiresAt"] = "2026-01-02T00:00:00Z";
        builder.Configuration["HealthChecks:Expose"] = "true";
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        builder.Services.AddControllers();
        builder.Services.AddHealthChecks();
        builder.Services.AddScoped<AdvisorApi>();
        builder.Services.AddScoped<ConversationHistoryApi>();
        builder.Services.AddScoped<ProposalInboxApi>();
        builder.Services.AddScoped<McpDisclosure>();
        builder.Services.AddSingleton<WorkspaceBackups>(_ => throw new NotSupportedException());
        builder.Services.AddScoped<ErasureApi>(_ => throw new NotSupportedException());
        builder.Services.AddScoped<ConnectorErasureApi>(_ => throw new NotSupportedException());
        builder.Services.AddScoped<IReadModels>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<DevicePairing>(_ => throw new NotSupportedException());
        builder.Services.AddMcpServer().WithHttpTransport(options => { options.SessionMode = HttpServerSessionMode.Stateless; options.EnableLegacySse = false; });

        // Inspect the same endpoint registration as production, without starting the host or Chronicle.
        await using var app = builder.Build();
        app.MapAtlasEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).Cast<RouteEndpoint>().ToArray();
        var unclassifiedRoutes = routes.Where(endpoint => !HasAudience(endpoint.Metadata))
            .SelectMany(RouteSignatures).Order(StringComparer.Ordinal).ToArray();
        // Exact inventory: stale exemptions, new methods and duplicate routes also fail.
        unclassifiedRoutes.ShouldEqual(ReviewedNonExportRoutes(mcpEnabled).Order(StringComparer.Ordinal).ToArray());
        Assert.Contains(routes, endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null &&
            IsPrivate(endpoint.Metadata));
        var levelSplits = Assert.Single(routes, endpoint => RouteSignatures(endpoint).Contains("POST /api/addon/level-splits/export"));
        Assert.True(IsPrivate(levelSplits.Metadata));
        var mcp = Assert.Single(routes, endpoint => endpoint.RoutePattern.RawText?.Trim('/') == "mcp");
        Assert.Equal(mcpEnabled, IsPrivate(mcp.Metadata));
        Assert.Equal(mcpEnabled, mcp.Metadata.GetMetadata<LocalBoundary>() is { Mcp: true });

        // A private MVC action must not also be reachable through Arc's command/query dispatch.
        var arcAliases = routes.Where(endpoint => IsPrivate(endpoint.Metadata))
            .Select(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>())
            .OfType<ControllerActionDescriptor>()
            .Where(action => action.MethodInfo.IsCommand() || action.MethodInfo.IsQuery())
            .Select(action => action.DisplayName);
        Assert.Empty(arcAliases);

        // Arc's model-bound query routes use the feature namespace and query name. Arc does not
        // copy arbitrary query attributes to transport endpoints, so private exports must not use them.
        var unclassifiedQueries = assembly.GetTypes().Where(type => type.IsReadModel())
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName && method.IsValidQueryFor(type)))
            .Where(method => IsExportLike($"{method.DeclaringType!.Namespace}.{method.Name}") ||
                method.DeclaringType.Namespace?.StartsWith("ForeverAtlas.Advisor.", StringComparison.Ordinal) == true)
            .Where(method => method.GetCustomAttribute<ExportAudienceAttribute>()?.Audience != ExportAudience.Shareable &&
                string.IsNullOrWhiteSpace(method.GetCustomAttribute<NotAnExportAttribute>()?.Reason))
            .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}");
        Assert.Empty(unclassifiedQueries);
    }

    [Theory]
    [InlineData("ForeverAtlas.Diagnostics.Crashes.Reports")]
    [InlineData("ForeverAtlas.Settings.Storage.Backups")]
    [InlineData("ForeverAtlas.Settings.Storage.Backups.Preparing")]
    [InlineData("ForeverAtlas.Groups.Council.Board")]
    [InlineData("ForeverAtlas.Groups.Council.Wanted")]
    [InlineData("ForeverAtlas.Groups.Members")]
    [InlineData("ForeverAtlas.Groups.Members.Adding")]
    [InlineData("ForeverAtlas.Groups.Members.Forgetting")]
    [InlineData("ForeverAtlas.Workspaces.PlayersMet")]
    [InlineData("ForeverAtlas.Workspaces.PlayersMet.Disabling")]
    [InlineData("ForeverAtlas.Workspaces.PlayersMet.Enabling")]
    [InlineData("ForeverAtlas.Workspaces.PlayersMet.Forgetting")]
    [InlineData("ForeverAtlas.Workspaces.Workspace.Exporting.Limits")]
    public void should_require_local_access_for_arc_operations_in_converted_namespaces(string operationNamespace)
    {
        var operations = typeof(AtlasEndpoints).Assembly.GetTypes()
            .Where(type => type.Namespace == operationNamespace && (type.IsCommand() || type.IsReadModel()))
            .ToArray();

        // A stale namespace must fail rather than silently dropping coverage.
        operations.ShouldNotBeEmpty();
        operations.Where(type => !type.IsDefined(typeof(LocalOperationAttribute), inherit: false))
            .Select(type => type.FullName).ShouldBeEmpty();
    }

    [Fact]
    public void should_classify_the_export_limits_query_as_not_an_export()
    {
        var method = typeof(ExportLimits).GetMethod(nameof(ExportLimits.ForWorkspace));

        string.IsNullOrWhiteSpace(method?.GetCustomAttribute<NotAnExportAttribute>()?.Reason).ShouldBeFalse();
    }

    [Fact]
    public void should_classify_coach_views_at_their_delivery_boundaries()
    {
        var query = typeof(GoldCoachView).GetMethod(nameof(GoldCoachView.GoldCoachForWorkspace));
        var tool = typeof(LocalMcpTools).GetMethod(nameof(LocalMcpTools.GoldCoach));

        string.IsNullOrWhiteSpace(query?.GetCustomAttribute<NotAnExportAttribute>()?.Reason).ShouldBeFalse();
        Assert.Equal(ExportAudience.Private, tool?.GetCustomAttribute<ExportAudienceAttribute>()?.Audience);
    }

    static IReadOnlyList<string> ReviewedNonExportRoutes(bool mcpEnabled)
    {
        List<string> routes =
        [
            // SPA shell, health probes and pairing handshake do not export workspace data.
            "GET /{*path:nonfile}",
            "HEAD /{*path:nonfile}",
            "* /alive",
            "* /health",
            "POST /api/device-pairing",
            "POST /api/security/pairing/code",

            // Local provider settings, consent and decisions; no provider evidence is sent.
            "GET /api/advisor/{workspaceId:guid}",
            "POST /api/advisor/{workspaceId:guid}/provider",
            "POST /api/advisor/{workspaceId:guid}/disable",
            "POST /api/advisor/{workspaceId:guid}/privacy",
            "POST /api/advisor/{workspaceId:guid}/consent",
            "POST /api/advisor/{workspaceId:guid}/revoke",
            "POST /api/advisor/{workspaceId:guid}/conversations/{id:guid}/rename",
            "POST /api/advisor/{workspaceId:guid}/conversations/{id:guid}/delete",
            "POST /api/advisor/{workspaceId:guid}/proposals/settings",
            "POST /api/advisor/{workspaceId:guid}/proposals/{proposalId:guid}/approve",
            "POST /api/advisor/{workspaceId:guid}/proposals/{proposalId:guid}/reject",

            // Callback returns a clean local redirect, no workspace content; it validates single-use state and a browser nonce.
            "GET /api/settings/blizzard/callback",

            // In-app health (redacted, loopback only, no-store); crash capture writes locally; the bundle download has a Shareable audience.
            "GET /api/diagnostics/health",
            "POST /api/diagnostics/crashes",

            // Demo seeding, combat-log upload and group history import.
            "POST /api/dev/stress-workspace",
            "POST /api/progression/combat-logs/{workspaceId:guid}/upload",
            "POST /api/workspaces/{workspaceId:guid}/players-met/import",

            // Owner-only preferences; the file route has a Private audience.
            "PUT /api/storage/workspace-backups/preferences",

            // Owner erasure controls and status. Connector placeholders only return 403.
            "GET /api/workspaces/{workspace:guid}/erasure",
            "POST /api/workspaces/{workspace:guid}/erasure",
            "POST /api/workspaces/{workspace:guid}/erasure/owner-code",
            "POST /api/workspaces/{workspace:guid}/erasure/retry",

            // Owner-only credential lifecycle. Issuance returns a pairing secret, not workspace content.
            "POST /api/workspaces/{workspace:guid}/connector-cleanup-credential",
            "DELETE /api/workspaces/{workspace:guid}/connector-cleanup-credential",

            // Direct-loopback Connector protocol: scoped pending IDs and receipt counts, not workspace content.
            "GET /api/workspaces/erasure/pending-connector-cleanup",
            "POST /api/workspaces/erasure/connector-cleanup-confirmed"
        ];

        if (!mcpEnabled) routes.Add("* /mcp"); // Disabled MCP only returns 404.
        return routes;
    }

    static IEnumerable<string> RouteSignatures(RouteEndpoint endpoint)
    {
        var route = endpoint.RoutePattern.RawText?.Trim('/') ?? throw new InvalidOperationException($"Missing route template for {endpoint.DisplayName}.");
        var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods;
        // '*' describes an endpoint without a method constraint; it never matches a method-specific registration.
        return methods is { Count: > 0 } ? methods.Select(method => $"{method} /{route}") : [$"* /{route}"];
    }

    static bool IsExportLike(string route) => _exportTerms.Any(term => route.Contains(term, StringComparison.OrdinalIgnoreCase));

    static bool IsPrivate(EndpointMetadataCollection metadata) =>
        metadata.GetOrderedMetadata<ExportAudienceAttribute>().Any(marker => marker.Audience == ExportAudience.Private);

    static bool HasAudience(EndpointMetadataCollection metadata) =>
        metadata.GetOrderedMetadata<ExportAudienceAttribute>().Any(marker => marker.Audience is ExportAudience.Private or ExportAudience.Shareable);
}
