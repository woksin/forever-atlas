using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class AtlasPrivateSavedVariables
{
    internal const string Assignment = "ForeverAtlasPlayersMet";

    // Exact literal assignment ranges, not line or brace matching: keep all other SavedVariables bytes intact.
    internal static byte[]? WithoutHistory(byte[] bytes)
    {
        if (bytes.AsSpan().IndexOf("ForeverAtlasPlayersMet"u8) < 0) return bytes;
        if (bytes.Length > LuaParseLimits.Default.MaxInputBytes) return null;
        try
        {
            var content = LuaDataParser.Utf8.GetString(bytes);
            Range? history = null;
            _ = new LuaLiteralReader(content, LuaParseLimits.Default).ReadAssignments((name, start, end) =>
            {
                if (name == Assignment) history = start..end;
            });
            return history is { } range ? LuaDataParser.Utf8.GetBytes(content.Remove(range.Start.Value, range.End.Value - range.Start.Value)) : bytes;
        }
        catch (Exception error) when (error is DecoderFallbackException or LuaSyntaxException)
        {
            return null;
        }
    }
}
