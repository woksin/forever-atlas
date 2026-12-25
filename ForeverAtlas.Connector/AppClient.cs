using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Agenda.Lockouts.BossAttempts;
using ForeverAtlas.Characters.Performance;
using ForeverAtlas.Infrastructure.Http;
using ForeverAtlas.Recap.Screenshots.Indexing;
using ForeverAtlas.Settings.Addons.ErrorDigest;
using ForeverAtlas.Settings.Addons.Loadout;
using ForeverAtlas.Settings.MacroLibrary;
using ForeverAtlas.Settings.SettingDrift;

namespace ForeverAtlas.Connector;

internal sealed class AppClient(ConnectorSettings settings) : IDisposable
{
    const int MaxResponseBytes = 32 * 1024 * 1024; // Import previews can contain the normalized export.
    const int MaxListingBytes = 1024 * 1024;
    const int MaxCommandDepth = 32;
    const string InvalidNotices = "The local app returned invalid client change notices.";
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(30);
    static readonly JsonSerializerOptions _responseJson = new(ConnectorSettings.Json)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict
    };

    readonly HttpClient _http = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, UseCookies = true })
    {
        BaseAddress = settings.LocalEndpoint()
    };

    readonly HttpClient? _cleanupHttp = settings.ErasureCleanupCredential is { Length: 64 } credential && credential.All(Uri.IsHexDigit)
        ? new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, UseCookies = false }) { BaseAddress = settings.LocalEndpoint() }
        : null;

    async Task OpenLocalSession(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/local-session");
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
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
        if (drift.ValueKind == JsonValueKind.Null) return null;
        var check = drift.Deserialize<ConnectorAdapterDrift>(_responseJson);
        if (check is not { Adapter.Length: > 0, Differences: { } differences } || differences.Any(field =>
            field is not { Path.Length: > 0, Expected.Length: > 0, Actual.Length: > 0 }))
            throw new InvalidDataException("The local app did not return a valid adapter check.");
        return check;
    }

    internal async Task WriteClientChangeNotices(CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        ClientChangeListing? listing;
        try
        {
            using var response = await _http.GetAsync($"/api/accounts/import/client-changes/client-changes-for-workspace?workspaceId={settings.WorkspaceId:D}&waitForFirstResult=true&waitForFirstResultTimeout=2", HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (!response.IsSuccessStatusCode) return;
            using var document = await ReadJson(response, MaxListingBytes, deadline.Token);
            listing = document.Deserialize<ClientChangeListing>(_responseJson);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException)
        {
            Console.Error.WriteLine(InvalidNotices);
            return;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            // Status and drift reports still work without a running or updated app.
            return;
        }
        if (listing is { IsSuccess: true, Data: { Notices: { } notices } data } && data.WorkspaceId == settings.WorkspaceId)
        {
            var now = DateTimeOffset.UtcNow;
            var plausible = notices.OfType<ConnectorClientChangeNotice>().Where(notice => IsPlausible(notice, now)).ToArray();
            if (plausible.Length < notices.Length) Console.Error.WriteLine(InvalidNotices);
            foreach (var notice in plausible) notice.Write();
        }
    }

    static bool IsPlausible(ConnectorClientChangeNotice notice, DateTimeOffset now) =>
        notice.LatestObservationAt > DateTimeOffset.UnixEpoch && notice.LatestObservationAt <= now &&
        (notice.FirstAffectedAt is not { } first || (first > DateTimeOffset.UnixEpoch && first <= notice.LatestObservationAt));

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
        using var deadline = Deadline(cancellationToken);
        using var result = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        // Older or non-direct-loopback deployments still accept the ordinary character import.
        if (result.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.Forbidden or HttpStatusCode.MethodNotAllowed))
            result.EnsureSuccessStatusCode();
    }

    internal Task<JsonElement> ImportBossStats(Guid characterId, string addon, DateTimeOffset fileModifiedAt,
        BossAttemptRow[] rows, CancellationToken cancellationToken) => Send("/api/agenda/lockouts/boss-attempts/importing",
            new { settings.WorkspaceId, CharacterId = characterId, Addon = addon, FileModifiedAt = fileModifiedAt, Rows = rows }, cancellationToken);

    internal Task<JsonElement> ImportDetails(Guid characterId, DateTimeOffset fileModifiedAt, PerformanceRow[] rows,
        CancellationToken cancellationToken) => Send("/api/characters/performance/importing",
            new { settings.WorkspaceId, CharacterId = characterId, FileModifiedAt = fileModifiedAt, Rows = rows }, cancellationToken);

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
            items.ValueKind != JsonValueKind.Number || !items.TryGetInt32(out var count) || count < 0)
            throw new InvalidDataException("The app did not return an Auctionator import outcome.");
        return outcome;
    }

    internal async Task ReportAddons(AddonReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/addons/report", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task ReportAddonErrors(AddonErrorReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/addons/error-digest", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task ReportAddonLoadout(AddonLoadoutReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/addons/loadout", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task ReportMacroLibrary(MacroLibraryReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/macro-library/reporting", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task ReportSettingDrift(SettingDriftReport report, CancellationToken cancellationToken) =>
        await Send("/api/settings/setting-drift", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task ReportScreenshotListing(ScreenshotListingReport report, CancellationToken cancellationToken) =>
        await Send("/api/recap/screenshots/indexing", new { settings.WorkspaceId, Report = report }, cancellationToken);

    internal async Task<bool> HasNonDemoWorkspace(CancellationToken cancellationToken)
    {
        using var deadline = Deadline(cancellationToken);
        using var response = await _http.GetAsync("/api/workspaces/workspace/listing/all-workspaces?waitForFirstResult=true&waitForFirstResultTimeout=5",
            HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        response.EnsureSuccessStatusCode();
        using var document = await ReadJson(response, MaxListingBytes, deadline.Token);
        var listing = document.Deserialize<WorkspaceListing>(_responseJson);
        return listing is { IsSuccess: true, Data: { } workspaces } &&
            workspaces.Any(workspace => workspace is { IsDemo: false } && workspace.Id == settings.WorkspaceId);
    }

    /// <summary>Whether the player confirmed that this entry is another character. A failed lookup throws; it never means unlinked.</summary>
    internal async Task<AddonExportTarget> ExportTargetFor(AddonCharacter character, CancellationToken cancellationToken)
    {
        using var deadline = Deadline(cancellationToken);
        await OpenLocalSession(deadline.Token);
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"/api/characters/identity/review/identity-review-for-workspace?workspaceId={settings.WorkspaceId:D}&waitForFirstResult=true&waitForFirstResultTimeout=5");
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException("The local app refused the operation.", null, response.StatusCode);
        using var document = await ReadJson(response, MaxListingBytes, deadline.Token);
        if (document.Deserialize<IdentityReviewListing>(_responseJson) is not { IsSuccess: true, Data.Links: { } links } ||
            links.Any(link => link is not { Kept: { } kept, Alias: { } alias } || kept.Id == Guid.Empty || alias.Id == Guid.Empty))
            throw new InvalidDataException("The local app did not return valid character links.");
        return links.FirstOrDefault(link => link!.Alias!.Id == character.Id) is { Kept: { } target }
            ? new AddonExportTarget.Linked(target.Id) : new AddonExportTarget.Own(character.Id);
    }

    internal async Task<AddonExport> Export(AddonExportKind kind, Guid characterId, string characterKey, CancellationToken cancellationToken)
    {
        using var deadline = Deadline(cancellationToken);
        var route = AddonExport.RouteFor(kind);
        await OpenLocalSession(deadline.Token);
        using var request = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = JsonContent.Create(new { settings.WorkspaceId, CharacterId = characterId, CharacterKey = characterKey })
        };
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            return new AddonExport.Refused(await RefusalReasons(response, characterKey, deadline.Token));
        if (response.StatusCode != HttpStatusCode.OK) throw new HttpRequestException("The local app refused the operation.", null, response.StatusCode);
        if (response.Content.Headers.ContentType?.MediaType is not "application/json")
            throw new InvalidDataException("The local app did not return an addon export.");
        return new AddonExport.Document(await ReadExport(response.Content, deadline.Token));
    }

    static async Task<byte[]> ReadExport(HttpContent content, CancellationToken cancellationToken)
    {
        try
        {
            // Counts the bytes as they arrive; Content-Length can only refuse earlier.
            await content.LoadIntoBufferAsync(AddonExport.MaxBytes, cancellationToken);
        }
        catch (HttpRequestException error) when (error.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            throw new InvalidDataException("The addon export exceeded the size limit.");
        }
        return await content.ReadAsByteArrayAsync(cancellationToken);
    }

    // Some refusals carry no reasons, and an unreadable one is still a refusal.
    static async Task<string[]> RefusalReasons(HttpResponseMessage response, string characterKey, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await ReadJson(response, AddonExport.MaxRefusalBytes, cancellationToken);
            return AddonExport.ReasonsFrom(document.RootElement, characterKey);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or InvalidOperationException)
        {
            return [];
        }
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

    internal async Task<PendingWorkspaceErasure?> PendingErasure(CancellationToken token)
    {
        if (string.IsNullOrEmpty(settings.ErasureCleanupCredential)) return null;
        if (_cleanupHttp is null) throw MissingCleanupCredential();
        using var deadline = Deadline(token);
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/workspaces/erasure/pending-connector-cleanup?workspace={settings.WorkspaceId:D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ErasureCleanupCredential);
        using var response = await _cleanupHttp.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.NoContent)
            return null;
        response.EnsureSuccessStatusCode();
        using var document = await ReadJson(response, 4096, deadline.Token);
        var pending = document.RootElement.Deserialize<PendingWorkspaceErasure>(_responseJson);
        return pending is { ErasureId: var id } && id != Guid.Empty && pending.WorkspaceId == settings.WorkspaceId
            ? pending : throw new InvalidDataException("The local app returned an invalid cleanup request.");
    }

    internal async Task ConfirmErasure(CleanupReceipt receipt, CancellationToken token)
    {
        if (_cleanupHttp is null) throw MissingCleanupCredential();
        using var deadline = Deadline(token);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/workspaces/erasure/connector-cleanup-confirmed") { Content = JsonContent.Create(receipt) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ErasureCleanupCredential);
        using var response = await _cleanupHttp.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.NoContent) throw new InvalidDataException("The local app did not acknowledge the cleanup receipt.");
    }

    internal static bool IsCleanupAuthorizationRefusal(Exception error) =>
        error is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden };

    static HttpRequestException MissingCleanupCredential() =>
        new("The Connector cleanup key is missing or invalid.", null, HttpStatusCode.Unauthorized);

    async Task<JsonElement> Send<T>(string route, T body, CancellationToken cancellationToken)
    {
        // Use the same session and origin policy as the browser; there is no connector bypass.
        using var deadline = Deadline(cancellationToken);
        await OpenLocalSession(deadline.Token);
        using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
        AddLocalRequestHeaders(request);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (!response.IsSuccessStatusCode) throw new HttpRequestException("The local app refused the operation.", null, response.StatusCode);
        using var document = await BoundedHttpResponse.ReadJson(response.Content, MaxResponseBytes, MaxCommandDepth, deadline.Token);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("isSuccess", out var success) || success.ValueKind != JsonValueKind.True)
            throw new InvalidDataException("The local app rejected the import data or workspace.");
        return document.RootElement.TryGetProperty("response", out var payload) ? payload.Clone() : default;
    }

    static Task<JsonDocument> ReadJson(HttpResponseMessage response, int maxBytes, CancellationToken cancellationToken) =>
        BoundedHttpResponse.ReadJson(response.Content, maxBytes, ConnectorSettings.Json.MaxDepth, cancellationToken);

    static CancellationTokenSource Deadline(CancellationToken cancellationToken)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_timeout);
        return deadline;
    }

    public void Dispose()
    {
        _cleanupHttp?.Dispose();
        _http.Dispose();
    }

    sealed record ClientChangeListing([property: JsonRequired] bool IsSuccess, ClientChangeData? Data);
    sealed record ClientChangeData([property: JsonRequired] Guid WorkspaceId, ConnectorClientChangeNotice?[]? Notices);
    sealed record IdentityReviewListing([property: JsonRequired] bool IsSuccess, IdentityReviewData? Data);
    sealed record IdentityReviewData(IdentityLinkRow?[]? Links);
    sealed record IdentityLinkRow(LinkedCharacter? Kept, LinkedCharacter? Alias);
    sealed record LinkedCharacter([property: JsonRequired] Guid Id);
    sealed record WorkspaceListing([property: JsonRequired] bool IsSuccess, WorkspaceRow?[]? Data);
    sealed record WorkspaceRow([property: JsonRequired] Guid Id, [property: JsonRequired] bool? IsDemo);
}
