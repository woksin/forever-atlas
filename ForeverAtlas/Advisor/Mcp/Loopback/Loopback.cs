using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Advisor.Mcp.Proposals.Proposing;
using ForeverAtlas.Advisor.Tools.Catalog;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Today.Overview;
using ForeverAtlas.Workspaces;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ForeverAtlas.Advisor.Mcp.Loopback;

internal sealed class McpGrant(WorkspaceId workspaceId, byte[] tokenHash, DateTimeOffset expiresAt)
{
    readonly byte[] _auditKey = RandomNumberGenerator.GetBytes(32);

    public WorkspaceId WorkspaceId { get; } = workspaceId;
    public Guid PublicId { get; } = Guid.NewGuid();
    public DateTimeOffset ExpiresAt { get; } = expiresAt;

    public static McpGrant? Read(IConfigurationSection configuration, TimeProvider clock)
    {
        if (!Guid.TryParse(configuration["WorkspaceId"], out var id) || id == Guid.Empty) return null;
        var now = clock.GetUtcNow();
        if (!DateTimeOffset.TryParse(configuration["ExpiresAt"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiry) ||
            expiry <= now || expiry - now > TimeSpan.FromDays(30)) return null;

        var token = configuration["Token"];
        if (token is null || Hash(token) is not { } hash) return null;
        if (token.Select(char.ToUpperInvariant).Distinct().Count() < 16) return null;

        return new(id, hash, expiry);
    }

    public bool Allows(HttpRequest request, TimeProvider clock)
    {
        var header = request.Headers.Authorization.ToString();
        return ExpiresAt > clock.GetUtcNow() && header.Length == 71 && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
            Hash(header[7..]) is { } candidate && CryptographicOperations.FixedTimeEquals(tokenHash, candidate);
    }

    internal byte[] HashAuditInput(string input) => HMACSHA256.HashData(_auditKey, Encoding.UTF8.GetBytes(input));

    static byte[]? Hash(string? hex) => hex?.Length == 64 && hex.All(Uri.IsHexDigit) ? SHA256.HashData(Convert.FromHexString(hex)) : null;
}

[McpServerToolType]
internal sealed partial class LocalMcpTools(IHttpContextAccessor accessor)
{
    [McpServerTool(Name = "get_capability_catalog", ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List the versioned Forever Atlas capabilities, including enabled proposal tools and planned tools that are not callable.")]
    public Task<CatalogResponse> Catalog(CancellationToken token) => Read("get_capability_catalog", token, async (_, _, _) =>
        new CatalogResponse(ToolCatalog.Version, await ProposalTools.Available(accessor.HttpContext)
            ? [.. ToolCatalog.Entries, new(WriteToolArguments.Reminder, "Agenda", "write", false),
                new(WriteToolArguments.Goal, "Guide", "write", false)]
            : ToolCatalog.Entries), result => result.Tools.Length);

    [McpServerTool(Name = ToolCatalog.Characters, ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List observed characters in the credential's workspace, with per-section completeness and timestamps.")]
    public Task<ToolPage<CharacterObservation>> Characters(CancellationToken token, [Description("Zero-based page, 0–99; up to 20 rows.")] int page = 0) =>
        Paged(ToolCatalog.Characters, page, token, (tools, scope, deadline) => tools.Characters(scope, page, deadline));

    [McpServerTool(Name = ToolCatalog.Character, ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Get one observed character by an ID returned by list_characters, scoped to this credential.")]
    public Task<CharacterObservation> Character(Guid characterId, CancellationToken token) =>
        Read(ToolCatalog.Character, token, async (tools, scope, deadline, audit) =>
        {
            if (characterId == Guid.Empty) throw new McpException("Invalid character ID.");
            audit(characterId.ToString("N"));
            return await tools.Character(scope, characterId, deadline) ?? throw new McpException("Character not found in the authorized workspace.");
        }, _ => 1);

    [McpServerTool(Name = ToolCatalog.Inventory, ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Summarize bag and bank observation coverage and the total character row count. Unknown does not mean empty. No item holdings are returned.")]
    public Task<InventoryObservationPage> Inventory(CancellationToken token, [Description("Zero-based page, 0–99; up to 20 rows.")] int page = 0) =>
        Read(ToolCatalog.Inventory, token, WithPage(page, (tools, scope, deadline) => tools.Inventory(scope, page, deadline)), result => result.Items.Length);

    [McpServerTool(Name = ToolCatalog.Today, ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read the deterministic Today account summary, including observed time and unknown counts.")]
    public Task<TodayObservation> Today(CancellationToken token) => Read(ToolCatalog.Today, token, async (tools, scope, deadline) =>
        new TodayObservation(WorkspaceReads.RosterSource, await tools.Today(scope, deadline)), _ => 1);

    [McpServerTool(Name = ToolCatalog.Imports, ReadOnly = true, Destructive = false, OpenWorld = false, UseStructuredContent = true)]
    [Description("List import metadata for the authorized workspace. No raw import contents are returned.")]
    public Task<ToolPage<ImportObservation>> Imports(CancellationToken token, [Description("Zero-based page, 0–99; up to 20 rows.")] int page = 0) =>
        Paged(ToolCatalog.Imports, page, token, (tools, scope, deadline) => tools.Imports(scope, page, deadline));

    Task<ToolPage<T>> Paged<T>(string tool, int page, CancellationToken token,
        Func<WorkspaceReads, WorkspaceToolScope, CancellationToken, Task<ToolPage<T>>> read) =>
        Read(tool, token, WithPage(page, read), result => result.Items.Length);

    static AuditedRead<T> WithPage<T>(int page, Func<WorkspaceReads, WorkspaceToolScope, CancellationToken, Task<T>> read) =>
        (tools, scope, deadline, audit) =>
        {
            ValidatePage(page);
            audit(page.ToString(CultureInfo.InvariantCulture));
            return read(tools, scope, deadline);
        };

    static void ValidatePage(int page)
    {
        if (page is < 0 or > WorkspaceReads.MaxPage) throw new McpException("Page must be between 0 and 99.");
    }

    Task<T> Read<T>(string tool, CancellationToken token,
        Func<WorkspaceReads, WorkspaceToolScope, CancellationToken, Task<T>> read, Func<T, int> count) =>
        Read(tool, token, (tools, scope, deadline, audit) =>
        {
            audit("");
            return read(tools, scope, deadline);
        }, count);

    delegate Task<T> AuditedRead<T>(WorkspaceReads tools, WorkspaceToolScope scope, CancellationToken deadline, Action<string> audit);

    async Task<T> Read<T>(string tool, CancellationToken token, AuditedRead<T> read, Func<T, int> count)
    {
        var http = accessor.HttpContext ?? throw new McpException("Not authorized.");
        var clock = http.RequestServices.GetRequiredService<TimeProvider>();
        var logger = http.RequestServices.GetRequiredService<ILogger<LocalMcpTools>>();
        var started = clock.GetTimestamp();
        byte[]? inputHash = null;
        var outcome = "Denied";
        var itemCount = 0;
        try
        {
            if (http.Features.Get<McpGrant>() is not { } grant || !grant.Allows(http.Request, clock)) throw new McpException("Not authorized.");
            await using var services = http.RequestServices.CreateAsyncScope();
            var models = services.ServiceProvider.GetRequiredService<IReadModels>();
            if (await WorkspaceToolAccess.AuthorizeLocalWorkspace(grant.WorkspaceId, models) is not { } scope) throw new McpException("Not authorized.");
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token, http.RequestAborted);
            deadline.CancelAfter(TimeSpan.FromSeconds(5));
            outcome = "Invalid";
            var result = await read(services.ServiceProvider.GetRequiredService<WorkspaceReads>(), scope, deadline.Token,
                input => inputHash = grant.HashAuditInput(input));
            itemCount = count(result);
            outcome = "Ok";
            return result;
        }
        catch (McpException) { throw; }
        catch (Exception)
        {
            outcome = "Error";
            throw new McpException("The workspace observation could not be read.");
        }
        finally
        {
            ReviewedDiagnostic.Log(logger, LogLevel.Information,
                $"Local MCP {tool} catalog {ToolCatalog.Version}: {outcome}, {itemCount} results in {clock.GetElapsedTime(started).TotalMilliseconds} ms.", inputHash);
        }
    }
}

public sealed record CatalogResponse(string CatalogVersion, CatalogEntry[] Tools);
public sealed record TodayObservation(string Source, AccountSummary Observation);
