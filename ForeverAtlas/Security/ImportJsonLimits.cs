using System.Text;
using System.Text.Json;
using ForeverAtlas.Settings.SetupVault;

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

    internal static string? Refusal(ReadOnlySpan<byte> utf8, bool wrapsFiles = false, bool workspaceBackup = false, string? wrappedFileProperty = null)
    {
        var reader = new Utf8JsonReader(utf8, new JsonReaderOptions { MaxDepth = MaximumDepth + 1 });
        Span<int> entries = stackalloc int[MaximumDepth + 1];
        entries.Clear();
        var nodes = 0;
        var fileDepth = -1;
        var vaultSection = false;
        var vaultDetails = false;
        var vaultString = false;
        try
        {
            _utf8.GetCharCount(utf8);
            while (reader.Read())
            {
                var depth = reader.CurrentDepth;
                if (reader.TokenType is JsonTokenType.PropertyName)
                {
                    if (reader.ValueSpan.Length > MaximumStringBytes) return "An import JSON property name exceeds the string limit.";
                    if (depth == 1 && (wrapsFiles || wrappedFileProperty is not null))
                        fileDepth = wrappedFileProperty is not null ? (NameIs(ref reader, wrappedFileProperty) ? 1 : -1) : FileDepth(reader.GetString());
                    if (workspaceBackup)
                    {
                        if (depth == 1) vaultSection = NameIs(ref reader, "addonSetupVault");
                        if (depth <= 3) vaultDetails = vaultSection && depth == 3 && NameIs(ref reader, "details");
                        if (depth <= 4) vaultString = vaultDetails && depth == 4 && NameIs(ref reader, "importString");
                    }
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
                // A vault string can expand up to 6x when JSON escapes it. The workspace reader then
                // checks the actual UTF-8 byte count, and this exception does not change other import limits.
                var stringLimit = vaultString && depth == 4 ? 6 * AddonSetupDetails.MaximumStringBytes : MaximumStringBytes;
                if (reader.TokenType is JsonTokenType.String && reader.ValueSpan.Length > stringLimit && depth != fileDepth)
                    return "An import JSON string exceeds the size limit.";
            }
        }
        catch (Exception error) when (error is JsonException or DecoderFallbackException or InvalidOperationException)
        {
            return InvalidJson;
        }
        return nodes == 0 ? InvalidJson : null;
    }

    static bool NameIs(ref Utf8JsonReader reader, string name) => string.Equals(reader.GetString(), name, StringComparison.OrdinalIgnoreCase);

    static int FileDepth(string? property) =>
        string.Equals(property, "content", StringComparison.OrdinalIgnoreCase) ? 1 :
        string.Equals(property, "files", StringComparison.OrdinalIgnoreCase) ? 2 : -1;
}
