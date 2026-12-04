using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ModelContextProtocol.AspNetCore;

namespace ForeverAtlas.Advisor;

internal static class AdvisorHosting
{
    public static void AddAdvisor(this WebApplicationBuilder builder)
    {
        builder.Services.AddDataProtection();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<ProviderCredentials>();
        builder.Services.AddSingleton<AdvisorRuns>();
        builder.Services.AddScoped<AdvisorApi>();
        builder.Services.AddScoped<AdvisorEvidence>();
        builder.Services.AddScoped<WorkspaceReads>();
        builder.Services.AddScoped<AdvisorProvider>();
        builder.Services.AddSingleton<AdvisorTransport>();
        builder.Logging.AddFilter("ModelContextProtocol", LogLevel.None);
        builder.Services.AddMcpServer(options => options.ServerInfo = new() { Name = "Forever Atlas", Version = ToolCatalog.Version })
            .WithHttpTransport(options => { options.SessionMode = HttpServerSessionMode.Stateless; options.EnableLegacySse = false; })
            .WithTools<LocalMcpTools>();
    }

    public static void MapAdvisor(this WebApplication app)
    {
        var mcpGrant = McpGrant.Read(app.Configuration);
        var boundary = new AdvisorBoundary(mcpGrant, app.Services.GetRequiredService<TimeProvider>());
        app.Lifetime.ApplicationStopped.Register(boundary.Dispose);
        // Routing must run before the guard so aliases/escaping cannot bypass endpoint metadata checks.
        app.Use(boundary.Invoke);

        var advisor = app.MapGroup("/api/advisor").WithMetadata(new LocalBoundary(false));
        AdvisorApi.Map(advisor);
        if (mcpGrant is not null) app.MapMcp("/mcp").WithMetadata(new LocalBoundary(true));
        else app.Map("/mcp", () => Results.NotFound());
    }
}
