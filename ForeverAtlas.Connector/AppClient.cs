using System.Net;
using System.Net.Http.Json;
using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;
using System.Text.Json;

namespace ForeverAtlas.Connector;

internal sealed class AppClient(ConnectorSettings settings) : IDisposable
{
    readonly HttpClient _http = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, UseCookies = true })
    {
        BaseAddress = settings.LocalEndpoint(),
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 32 * 1024 * 1024
    };

    async Task OpenLocalSession(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/local-session");
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException("The local app refused the operation.", null, response.StatusCode);
    }

    void AddLocalRequestHeaders(HttpRequestMessage request)
    {
        request.Headers.Add("Origin", _http.BaseAddress!.GetLeftPart(UriPartial.Authority));
        request.Headers.Add("X-Forever-Atlas-Request", "1");
    }

    internal async Task<ConnectorAdapterDrift?> CheckLayout(string text, SavedFile source, bool report, CancellationToken cancellationToken)
    {
        var adapter = Path.GetFileName(settings.SourcePath(source)) == "AltsForever.lua" ? "alts-forever" : "forever-atlas-addon";
        var response = await Send("/api/accounts/import/adapter-drift/checking",
            new { settings.WorkspaceId, AdapterId = adapter, Files = new[] { text }, Report = report }, cancellationToken);
        if (response.ValueKind != JsonValueKind.Object || !response.TryGetProperty("drift", out var drift))
            throw new InvalidDataException("The local app did not return a valid adapter check.");
        return drift.ValueKind == JsonValueKind.Null ? null : drift.Deserialize<ConnectorAdapterDrift>(ConnectorSettings.Json);
    }

    internal async Task WriteClientChangeNotices(CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        ClientChangeListing? listing;
        try
        {
            using var response = await _http.GetAsync($"/api/accounts/import/client-changes/client-changes-for-workspace?workspaceId={settings.WorkspaceId:D}&waitForFirstResult=true&waitForFirstResultTimeout=2", deadline.Token);
            if (!response.IsSuccessStatusCode) return;
            listing = await response.Content.ReadFromJsonAsync<ClientChangeListing>(ConnectorSettings.Json, deadline.Token);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            // Status and drift reports still work without a running or updated app.
            return;
        }
        if (listing is { IsSuccess: true, Data: { Notices: { } notices } data } && data.WorkspaceId == settings.WorkspaceId)
        {
            foreach (var notice in notices) notice?.Write();
        }
    }

    internal async Task<JsonElement> Preview(string text, Guid? accountToken, CancellationToken cancellationToken)
    {
        var response = await Send("/api/accounts/import/upload", new { settings.WorkspaceId, Content = text, accountToken }, cancellationToken);
        if (!IsPreview(response)) throw new InvalidDataException("The local app did not return a valid import preview.");
        return response;
    }

    internal async Task Import(JsonElement preview, CancellationToken cancellationToken)
    {
        if (preview.GetProperty("alreadyImported").GetBoolean()) return;
        if (HasConflicts(preview)) throw new InvalidDataException("Review unresolved character conflicts in the app before syncing.");
        await Send("/api/accounts/import/importing", new { settings.WorkspaceId, Export = preview.GetProperty("export"), ViaConnector = true }, cancellationToken);
    }

    internal async Task ImportPlayersMet(string text, CancellationToken cancellationToken)
    {
        if (!text.Contains(AtlasPrivateSavedVariables.Assignment, StringComparison.Ordinal)) return;
        using var body = new ByteArrayContent(Encoding.UTF8.GetBytes(text));
        body.Headers.ContentType = new("application/octet-stream");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/workspaces/{settings.WorkspaceId:D}/players-met/import") { Content = body };
        request.Headers.Add("X-Atlas-Players-Met", "import");
        using var result = await _http.SendAsync(request, cancellationToken);
        // Older or non-direct-loopback deployments still accept the ordinary character import.
        if (result.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.Forbidden or HttpStatusCode.MethodNotAllowed))
            result.EnsureSuccessStatusCode();
    }

    internal async Task<JsonElement> ImportAuctionator(AuctionatorSource source, StableSnapshot snapshot, bool dryRun, CancellationToken cancellationToken)
    {
        var outcome = await Send("/api/market/sources/scan-importing", new
        {
            Content = snapshot.Text,
            snapshot.FileModifiedAt,
            Mappings = new[] { source.Mapping() },
            ConnectorWorkspaceId = settings.WorkspaceId,
            DryRun = dryRun
        }, cancellationToken);
        if (outcome.ValueKind != JsonValueKind.Object || !outcome.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Number || !items.TryGetInt32(out _))
            throw new InvalidDataException("The app did not return an Auctionator import outcome.");
        return outcome;
    }

    internal async Task ReportAddons(AddonReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/addons/report", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task<bool> HasNonDemoWorkspace(CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync("/api/workspaces/workspace/listing/all-workspaces?waitForFirstResult=true&waitForFirstResultTimeout=5", cancellationToken);
        response.EnsureSuccessStatusCode();
        var listing = await response.Content.ReadFromJsonAsync<WorkspaceListing>(ConnectorSettings.Json, cancellationToken);
        return listing is { IsSuccess: true, Data: { } workspaces } &&
            workspaces.Any(workspace => workspace is { IsDemo: false } && workspace.Id == settings.WorkspaceId);
    }

    static bool IsPreview(JsonElement response) => response.ValueKind == JsonValueKind.Object &&
        response.TryGetProperty("export", out var export) && export.ValueKind == JsonValueKind.Object &&
        response.TryGetProperty("characters", out var characters) && characters.ValueKind == JsonValueKind.Array &&
        response.TryGetProperty("warnings", out var warnings) && warnings.ValueKind == JsonValueKind.Array &&
        response.TryGetProperty("format", out var format) && format.ValueKind == JsonValueKind.String &&
        response.TryGetProperty("alreadyImported", out var duplicate) && duplicate.ValueKind is JsonValueKind.True or JsonValueKind.False;

    internal static bool HasConflicts(JsonElement preview) => preview.GetProperty("characters").EnumerateArray()
        .Any(character => character.ValueKind != JsonValueKind.Object ||
            !character.TryGetProperty("hasNameConflict", out var conflict) || conflict.ValueKind != JsonValueKind.False);

    async Task<JsonElement> Send<T>(string route, T body, CancellationToken cancellationToken)
    {
        // Use the same session and origin policy as the browser; there is no connector bypass.
        await OpenLocalSession(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException("The local app refused the operation.", null, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("isSuccess", out var success) || success.ValueKind != JsonValueKind.True)
            throw new InvalidDataException("The local app rejected the import data or workspace.");
        return document.RootElement.TryGetProperty("response", out var payload) ? payload.Clone() : default;
    }

    public void Dispose() => _http.Dispose();

    sealed record ClientChangeListing(bool IsSuccess, ClientChangeData? Data);
    sealed record ClientChangeData(Guid WorkspaceId, ConnectorClientChangeNotice?[]? Notices);
    sealed record WorkspaceListing(bool IsSuccess, WorkspaceRow?[]? Data);
    sealed record WorkspaceRow(Guid Id, bool? IsDemo);
}
