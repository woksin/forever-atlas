using System.Text.Json;
using ForeverAtlas.Infrastructure.Http;
using ForeverAtlas.Settings.Updates.Versions;
using OpenTelemetry;

namespace ForeverAtlas.Settings.Updates.Checking;

/// <summary>Reads public release metadata only. Never resolves assets or follows redirects.</summary>
internal static class PublicReleaseFeed
{
    const string ProjectReleaseFeed = "https://api.github.com/repos/woksin/forever-atlas/releases";
    const string LimitedReleaseFeed = ProjectReleaseFeed + "?per_page=20";
    const string ReleasePage = "https://github.com/woksin/forever-atlas/releases/tag/";
    const int MaximumBodyBytes = 512 * 1024;
    const int MaximumTagLength = 128;
    const int MaximumNameLength = 256;

    static readonly HttpClient _client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        ActivityHeadersPropagator = null,
        MaxResponseHeadersLength = 16,
        MaxResponseDrainSize = 0,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    });

    internal static async Task<ReleaseCheckResult> Check(ReleaseChannel channel, string? configuredUrl, CancellationToken cancellationToken)
    {
        var feedUrl = configuredUrl ?? LimitedReleaseFeed;
        if (feedUrl is not (ProjectReleaseFeed or LimitedReleaseFeed) || ReleaseVersion.Parse(InstalledVersions.AppVersion) is not { } installed)
            return new(ReleaseCheckStatus.Unavailable);

        using var instrumentation = SuppressInstrumentationScope.Begin(true);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var token = deadline.Token;
        using var request = new HttpRequestMessage(HttpMethod.Get, feedUrl);
        request.Headers.UserAgent.ParseAdd("ForeverAtlas-ReleaseCheck");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");

        try
        {
            using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (!response.IsSuccessStatusCode) return new(ReleaseCheckStatus.Unavailable);

            using var feed = await BoundedHttpResponse.ReadJson(response.Content, MaximumBodyBytes, 32, token);
            return feed.RootElement.ValueKind == JsonValueKind.Array
                ? FindNewerRelease(feed.RootElement, installed, channel)
                : new(ReleaseCheckStatus.Unavailable);
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or InvalidDataException or IOException or JsonException or InvalidOperationException)
        {
            return new(ReleaseCheckStatus.Unavailable);
        }
    }

    static ReleaseCheckResult FindNewerRelease(JsonElement feed, ReleaseVersion installed, ReleaseChannel channel)
    {
        PublishedRelease? newest = null;
        var highest = installed;
        foreach (var entry in feed.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object) continue;
            var tag = Text(entry, "tag_name", MaximumTagLength);
            if (tag is null || ReleaseVersion.Parse(tag) is not { } version ||
                !entry.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                !entry.TryGetProperty("published_at", out var published) || published.ValueKind != JsonValueKind.String ||
                !published.TryGetDateTimeOffset(out var publishedAt) ||
                Text(entry, "html_url", ReleasePage.Length + 3 * MaximumTagLength) is not { } url ||
                // Only the project's exact release page for this parsed tag, never an asset, redirect or arbitrary link.
                !(url == ReleasePage + tag || url == ReleasePage + Uri.EscapeDataString(tag))) continue;

            var preview = prerelease.GetBoolean() || version.IsPrerelease ||
                tag.StartsWith("alpha-v", StringComparison.Ordinal) || tag.StartsWith("beta-v", StringComparison.Ordinal);
            if (channel == ReleaseChannel.Stable && preview) continue;
            var order = version.CompareTo(highest);
            if (order < 0 || (order == 0 && (newest is null || publishedAt <= newest.PublishedAt))) continue;

            highest = version;
            newest = new(tag, Text(entry, "name", MaximumNameLength), preview, publishedAt, url);
        }
        return newest is null ? new(ReleaseCheckStatus.NoNewerRelease) : new(ReleaseCheckStatus.NewerRelease, newest);
    }

    static string? Text(JsonElement entry, string property, int maxLength) =>
        entry.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String &&
        value.GetString() is { Length: > 0 } text && text.Length <= maxLength ? text : null;
}
