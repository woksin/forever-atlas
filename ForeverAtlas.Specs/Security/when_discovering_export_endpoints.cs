using System.Reflection;
using Cratis.Arc.Commands;
using Cratis.Arc.Queries;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Advisor;
using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Mcp.Proposals.Inbox;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security.Pairing;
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
        builder.Configuration["Advisor:Mcp:Token"] = Convert.ToHexString(Enumerable.Range(0, 32).Select(value => (byte)value).ToArray());
        builder.Configuration["Advisor:Mcp:ExpiresAt"] = "2026-01-02T00:00:00Z";
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        builder.Services.AddControllers();
        builder.Services.AddHealthChecks();
        builder.Services.AddScoped<AdvisorApi>();
        builder.Services.AddScoped<ConversationHistoryApi>();
        builder.Services.AddScoped<ProposalInboxApi>();
        builder.Services.AddScoped<McpDisclosure>();
        builder.Services.AddScoped<IReadModels>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<DevicePairing>(_ => throw new NotSupportedException());
        builder.Services.AddMcpServer().WithHttpTransport(options => { options.SessionMode = HttpServerSessionMode.Stateless; options.EnableLegacySse = false; });

        // Inspect the same endpoint registration as production, without starting the host or Chronicle.
        await using var app = builder.Build();
        app.MapAtlasEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().ToArray();
        var missing = routes.Where(endpoint => NeedsClassification(endpoint.RoutePattern.RawText ?? "") &&
            !IsClassified(endpoint.Metadata)).Select(endpoint => endpoint.DisplayName).ToArray();
        Assert.Empty(missing);
        Assert.Contains(routes, endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is not null &&
            IsExportLike(endpoint.RoutePattern.RawText ?? ""));
        Assert.Contains(routes, endpoint => endpoint.RoutePattern.RawText?.TrimStart('/') == "mcp" &&
            IsPrivate(endpoint.Metadata) == mcpEnabled);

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

    static bool NeedsClassification(string route)
    {
        var path = new PathString($"/{route.TrimStart('/')}");
        return IsExportLike(route) || path.StartsWithSegments("/api/advisor") || path.StartsWithSegments("/mcp") ||
            path == "/api/diagnostics/health" || path == "/api/diagnostics/bundle" ||
            path == "/api/diagnostics/crashes" || path.Value?.Contains("/reports/", StringComparison.OrdinalIgnoreCase) == true;
    }

    static bool IsExportLike(string route) => _exportTerms.Any(term => route.Contains(term, StringComparison.OrdinalIgnoreCase));

    static bool IsPrivate(EndpointMetadataCollection metadata) =>
        metadata.GetOrderedMetadata<ExportAudienceAttribute>().Any(marker => marker.Audience == ExportAudience.Private);

    static bool IsClassified(EndpointMetadataCollection metadata) =>
        metadata.GetOrderedMetadata<ExportAudienceAttribute>().Any(marker => marker.Audience is ExportAudience.Private or ExportAudience.Shareable) ||
        metadata.GetOrderedMetadata<NotAnExportAttribute>().Any(marker => !string.IsNullOrWhiteSpace(marker.Reason));
}
