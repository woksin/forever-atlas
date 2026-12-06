using System.Text;
using System.Text.Json;

namespace ForeverAtlas.Security;

/// <summary>Checks import JSON before a DOM or command payload is materialized.</summary>
internal static class ImportJsonLimits
{
    internal const int MaximumDepth = 64;
    internal const int MaximumNodes = 2_000_000;
    internal const int MaximumEntriesPerContainer = 100_000;
    internal const int MaximumStringBytes = 64 * 1024;
    internal const string InvalidJson = "The import must contain valid JSON.";
    static readonly UTF8Encoding _utf8 = new(false, true);

    internal static string? Refusal(ReadOnlySpan<byte> utf8, bool wrapsFiles = false)
    {
        var reader = new Utf8JsonReader(utf8, new JsonReaderOptions { MaxDepth = MaximumDepth + 1 });
        Span<int> entries = stackalloc int[MaximumDepth + 1];
        entries.Clear();
        var nodes = 0;
        var fileDepth = -1;
        try
        {
            _utf8.GetCharCount(utf8);
            while (reader.Read())
            {
                var depth = reader.CurrentDepth;
                if (reader.TokenType is JsonTokenType.PropertyName)
                {
                    if (reader.ValueSpan.Length > MaximumStringBytes) return "An import JSON property name exceeds the string limit.";
                    if (wrapsFiles && depth == 1) fileDepth = FileDepth(reader.GetString());
                    continue;
                }
                if (reader.TokenType is JsonTokenType.EndArray or JsonTokenType.EndObject) continue;
                if (++nodes > MaximumNodes) return "The import JSON contains too many values.";
                if (++entries[depth] > MaximumEntriesPerContainer) return "An import JSON object or array contains too many entries.";
                if (reader.TokenType is JsonTokenType.StartArray or JsonTokenType.StartObject)
                {
                    if (depth >= MaximumDepth) return "The import JSON is nested too deeply.";
                    entries[depth + 1] = 0;
                }
                // The outer body cap bounds file text; the file's own reader checks its decoded size and contents.
                if (reader.TokenType is JsonTokenType.String && reader.ValueSpan.Length > MaximumStringBytes && depth != fileDepth)
                    return "An import JSON string exceeds the size limit.";
            }
        }
        catch (Exception error) when (error is JsonException or DecoderFallbackException or InvalidOperationException)
        {
            return InvalidJson;
        }
        return nodes == 0 ? InvalidJson : null;
    }

    static int FileDepth(string? property) =>
        string.Equals(property, "content", StringComparison.OrdinalIgnoreCase) ? 1 :
        string.Equals(property, "files", StringComparison.OrdinalIgnoreCase) ? 2 : -1;
}
