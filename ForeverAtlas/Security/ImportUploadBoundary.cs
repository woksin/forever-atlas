using System.Buffers;
using ForeverAtlas.Accounts.Import.AllTheThings;
using ForeverAtlas.Accounts.Import.DataStore;
using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Performance;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Groups.Council.Importing;

namespace ForeverAtlas.Security;

/// <summary>Bounds generated import commands before Arc reads or binds their JSON.</summary>
internal static class ImportUploadBoundary
{
    const long CanonicalBodyBytes = 32L * 1024 * 1024;
    const long AddonReportBodyBytes = 8L * 1024 * 1024;
    const long BossStatsBodyBytes = 96 * 1024;
    const string ShoppingListPreviewPath = "/api/market/shopping-lists/previewing";

    internal static Task Invoke(HttpContext http, RequestDelegate next)
    {
        if (!HttpMethods.IsPost(http.Request.Method)) return next(http);
        var path = http.Request.Path.Value?.TrimEnd('/').ToLowerInvariant();
        if (path == ShoppingListPreviewPath) http.Response.Headers.CacheControl = "no-store";
        return path switch
        {
            "/api/accounts/import/portable" or "/api/accounts/import/importing" => Read(http, next, CanonicalBodyBytes, wrapsFiles: false),
            "/api/farming/routes/saving-authored" => Read(http, next, WrappedBodyBytes(FarmRouteFile.MaxBytes), wrapsFiles: false),
            "/api/agenda/lockouts/boss-attempts/importing" => Read(http, next, BossStatsBodyBytes, wrapsFiles: false),
            "/api/characters/performance/importing" => Read(http, next, PerformanceLimits.MaxBodyBytes, wrapsFiles: false),
            "/api/groups/council/importing" => Read(http, next, WrappedBodyBytes(LootProfileReader.MaxBytes), wrapsFiles: false, wrappedFileProperty: "contents"),
            "/api/settings/addons/report" => Read(http, next, AddonReportBodyBytes, wrapsFiles: false),
            "/api/settings/addons/error-digest" => Read(http, next, 1024 * 1024, wrapsFiles: false),
            _ when FileBytes(path) is { } fileBytes => Read(http, next, WrappedBodyBytes(fileBytes), wrapsFiles: true),
            _ => next(http)
        };
    }

    internal static long WrappedBodyBytes(int fileBytes) => (2L * fileBytes) + 4096;

    internal static async Task Read(HttpContext http, RequestDelegate next, long maximumBytes, bool wrapsFiles, string? wrappedFileProperty = null)
    {
        var status = LocalRequest.LimitJsonBody(http, maximumBytes);
        if (status == StatusCodes.Status415UnsupportedMediaType)
        {
            await Refuse(http, status, "Import requests must be JSON.");
            return;
        }
        if (status != 0)
        {
            await RefuseBodySize(http, maximumBytes);
            return;
        }

        // Do not use EnableBuffering: raw player data must not spill to a temporary file.
        var original = http.Request.Body;
        using var buffer = new MemoryStream();
        try
        {
            if (!await CopyWithinLimit(original, buffer, maximumBytes, http.RequestAborted))
            {
                await RefuseBodySize(http, maximumBytes);
                return;
            }
        }
        catch (Microsoft.AspNetCore.Http.BadHttpRequestException error) when (error.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            await RefuseBodySize(http, maximumBytes);
            return;
        }
        var refusal = ImportJsonLimits.Refusal(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), wrapsFiles, wrappedFileProperty: wrappedFileProperty);
        if (refusal is not null)
        {
            await Refuse(http, StatusCodes.Status400BadRequest, refusal);
            return;
        }

        buffer.Position = 0;
        http.Request.Body = buffer;
        try { await next(http); }
        finally { http.Request.Body = original; }
    }

    static async Task<bool> CopyWithinLimit(Stream source, MemoryStream buffer, long maximumBytes, CancellationToken cancellationToken)
    {
        var chunk = ArrayPool<byte>.Shared.Rent(32 * 1024);
        try
        {
            while (await source.ReadAsync(chunk.AsMemory(), cancellationToken) is var count && count > 0)
            {
                var required = buffer.Length + count;
                if (required > maximumBytes) return false;
                if (required > buffer.Capacity)
                    buffer.Capacity = (int)Math.Min(maximumBytes, Math.Max(2L * buffer.Capacity, required));
                buffer.Write(chunk, 0, count);
            }
            return true;
        }
        finally { ArrayPool<byte>.Shared.Return(chunk, clearArray: true); }
    }

    // Keep route names in step with the command namespaces and the generated proxies.
    static int? FileBytes(string? path) => path switch
    {
        "/api/farming/routes/previewing-file" or "/api/farming/routes/importing-file" => FarmRouteFile.MaxBytes,
        "/api/accounts/import/loot-addons/previewing" or "/api/accounts/import/loot-addons/importing" or
        "/api/groups/loot-rules/decisions/previewing-import" or "/api/groups/loot-rules/decisions/importing" => LootAddonFile.MaxBytes,
        "/api/accounts/import/journalator/previewing" or "/api/accounts/import/journalator/importing" => JournalatorFile.MaxInputBytes,
        "/api/accounts/import/data-store/previewing" or "/api/accounts/import/data-store/importing" => DataStoreFiles.MaxBytes,
        "/api/accounts/import/all-the-things/previewing" or "/api/accounts/import/all-the-things/importing" => AllTheThingsFile.MaxBytes,
        "/api/accounts/import/upload" or "/api/accounts/import/adapter-drift/checking" or
        "/api/accounts/import/bag-sync/previewing" or "/api/accounts/import/bag-sync/importing" or
        "/api/accounts/import/syndicator/previewing" or "/api/accounts/import/syndicator/importing" or
        "/api/accounts/import/quest-progress/previewing" or "/api/accounts/import/quest-progress/importing" or
        "/api/characters/journey/previewing" or "/api/characters/journey/importing" or
        "/api/farming/gather-mate/importing" or "/api/farming/sessions/previewing-addon" or "/api/farming/sessions/importing-addon" or
        ShoppingListPreviewPath or
        "/api/market/sources/scan-previewing" or "/api/market/sources/scan-importing" or
        "/api/market/sources/saved-price-previewing" or "/api/market/sources/saved-price-importing" or
        "/api/progression/gear/gear-sets/previewing" or "/api/progression/gear/gear-sets/importing" => LuaParseLimits.Default.MaxInputBytes,
        _ => null
    };

    static Task RefuseBodySize(HttpContext http, long maximumBytes) =>
        Refuse(http, StatusCodes.Status413PayloadTooLarge, $"The import request exceeds the {maximumBytes} byte upload limit.");

    static Task Refuse(HttpContext http, int status, string reason)
    {
        http.Response.Headers.CacheControl = "no-store";
        http.Response.StatusCode = status;
        return http.Response.WriteAsJsonAsync(new { reason }, http.RequestAborted);
    }
}
