using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

public static class LuaDataParser
{
    internal static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public static LuaParseResult Parse(string content, LuaParseLimits limits)
    {
        limits = limits.Bounded();
        try
        {
            if (content.Length > limits.MaxInputBytes || Utf8.GetByteCount(content) > limits.MaxInputBytes)
            {
                return Failure(LuaParseErrorReason.InputTooLarge);
            }
        }
        catch (EncoderFallbackException)
        {
            return Failure(LuaParseErrorReason.InvalidEncoding);
        }

        return Read(content, limits);
    }

    public static LuaParseResult Parse(ReadOnlySpan<byte> content, LuaParseLimits limits)
    {
        limits = limits.Bounded();
        if (content.Length > limits.MaxInputBytes)
        {
            return Failure(LuaParseErrorReason.InputTooLarge);
        }

        try
        {
            return Read(Utf8.GetString(content), limits);
        }
        catch (DecoderFallbackException)
        {
            return Failure(LuaParseErrorReason.InvalidEncoding);
        }
    }

    static LuaParseResult Read(string content, LuaParseLimits limits)
    {
        try
        {
            return new(new LuaLiteralReader(content, limits).ReadAssignments(), null);
        }
        catch (LuaSyntaxException error)
        {
            return new(null, error.Error);
        }
    }

    static LuaParseResult Failure(LuaParseErrorReason reason) => new(null, new(1, 1, reason));
}

sealed class LuaSyntaxException(LuaParseError error) : Exception
{
    internal LuaParseError Error { get; } = error;
}
