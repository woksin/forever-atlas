using System.Text;
using System.Text.Json;
using ForeverAtlas.Security;

namespace ForeverAtlas.Farming.Routes;

internal static class FarmRouteFile
{
    internal const int MaxBytes = 64 * 1024;

    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    internal static FarmRouteDefinition? Read(string? content)
    {
        if (string.IsNullOrEmpty(content) || Encoding.UTF8.GetByteCount(content) > MaxBytes) return null;
        var bytes = Encoding.UTF8.GetBytes(content);
        if (ImportJsonLimits.Refusal(bytes, wrapsFiles: false) is not null) return null;
        try
        {
            return JsonSerializer.Deserialize<Document>(bytes, _json) is { Schema: 1, Route: { } route } && route.IsValid() ? route.Normalized() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    sealed record Document(int Schema, FarmRouteDefinition Route);
}
