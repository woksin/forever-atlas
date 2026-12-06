using ForeverAtlas.Advisor.Chat.Conversations;
using ForeverAtlas.Advisor.Chat.Evidence;
using ForeverAtlas.Advisor.Chat.GroundedChat;
using ForeverAtlas.Advisor.Mcp.Loopback;
using ForeverAtlas.Advisor.Mcp.Proposals.Inbox;
using ForeverAtlas.Advisor.Providers.Configuration;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Exporting;
using Microsoft.AspNetCore.DataProtection;
using ModelContextProtocol.AspNetCore;

namespace ForeverAtlas.Advisor;

internal static class AdvisorHosting
{
    public static void AddAdvisor(this WebApplicationBuilder builder)
    {
        var protection = builder.Services.AddDataProtection()
            .SetApplicationName("ForeverAtlas")
            .PersistKeysToFileSystem(CreateKeyRingDirectory());
        if (OperatingSystem.IsWindows()) protection.ProtectKeysWithDpapi();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddSingleton<ProviderCredentials>();
        builder.Services.AddScoped<CredentialSweep>();
        builder.Services.AddHostedService<StartupCredentialSweep>();
        builder.Services.AddSingleton<AdvisorRuns>();
        builder.Services.AddSingleton<AdvisorBudget>();
        builder.Services.AddSingleton<McpDisclosure>();
        builder.Services.AddScoped<AdvisorApi>();
        builder.Services.AddSingleton<ConversationStore>();
        builder.Services.AddScoped<ConversationHistoryApi>();
        builder.Services.AddScoped<ProposalInboxApi>();
        builder.Services.AddScoped<AdvisorEvidence>();
        builder.Services.AddScoped<WorkspaceReads>();
        builder.Services.AddScoped<AdvisorProvider>();
        builder.Services.AddSingleton<AdvisorTransport>();
        builder.Logging.AddFilter("ModelContextProtocol", LogLevel.None);
        builder.Services.AddMcpServer(options => options.ServerInfo = new() { Name = "Forever Atlas", Version = ToolCatalog.Version })
            .WithHttpTransport(options => { options.SessionMode = HttpServerSessionMode.Stateless; options.EnableLegacySse = false; })
            .WithTools<LocalMcpTools>()
            .WithPrompts<LocalMcpPrompts>()
            .WithResources<LocalMcpTools>()
            // ProposalTools are reachable only through the workspace-aware list/call filters.
            .WithTools<ProposalTools>()
            .WithRequestFilters(filters => filters.AddListToolsFilter(ProposalTools.FilterList)
                .AddCallToolFilter(McpReleaseBoundary.Tool).AddCallToolFilter(ProposalTools.FilterCall)
                .AddReadResourceFilter(McpReleaseBoundary.Resource).AddGetPromptFilter(McpReleaseBoundary.Prompt));
    }

    public static void MapAdvisor(this WebApplication app)
    {
        var clock = app.Services.GetRequiredService<TimeProvider>();
        var mcpConfiguration = app.Configuration.GetSection("Advisor:Mcp");
        var mcpGrant = McpGrant.Read(mcpConfiguration, clock);
        if (mcpGrant is null && mcpConfiguration.Exists())
            ReviewedDiagnostic.Log(app.Logger, LogLevel.Warning, "MCP grant configuration was rejected. The MCP endpoint is disabled.");

        var boundary = new AdvisorBoundary(mcpGrant, clock);
        app.Lifetime.ApplicationStopped.Register(boundary.Dispose);
        // Routing must run before the guard so aliases/escaping cannot bypass endpoint metadata checks.
        app.Use(boundary.Invoke);

        var advisor = app.MapGroup("/api/advisor").WithMetadata(new LocalBoundary(false));
        AdvisorApi.Map(advisor);
        ConversationHistoryApi.Map(advisor);
        ProposalInboxApi.Map(advisor);
        McpDisclosure.Map(advisor);
        if (mcpGrant is not null) app.MapMcp("/mcp").WithMetadata(new LocalBoundary(true), new ExportAudienceAttribute(ExportAudience.Private));
        else app.Map("/mcp", () => Results.NotFound())
            .WithMetadata(new NotAnExportAttribute("Disabled MCP returns only 404."));
    }

    static DirectoryInfo CreateKeyRingDirectory()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        if (!Path.IsPathFullyQualified(localData)) throw new IOException("The advisor key ring requires an absolute local application data path.");

        var path = Path.Combine(localData, "ForeverAtlas", "advisor-keyring");
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        var directory = OperatingSystem.IsWindows() ? Directory.CreateDirectory(path) : Directory.CreateDirectory(path, userOnly);
        if (directory.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("The advisor key ring directory must not be a symbolic link.");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(directory.FullName, userOnly);
        return directory;
    }
}
