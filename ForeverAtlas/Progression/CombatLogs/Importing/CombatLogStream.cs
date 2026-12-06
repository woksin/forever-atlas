using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

/// <summary>Hash raw bytes while handing at most one bounded line to the translator. Nothing buffers the HTTP body.</summary>
internal static class CombatLogStream
{
    internal const int MaximumBytes = 1024 * 1024 * 1024;
    const int MaximumLineBytes = 16 * 1024;
    const int MaximumLines = 12_000_000;
    internal const string BodyLimitMessage = "A combat log upload may not exceed 1 GiB.";
    static readonly UTF8Encoding _utf8 = new(false, true);

    internal static async Task<(CombatLogCapture? Capture, string? Refusal)> Read(Stream input, CombatLogParser parser, CancellationToken cancellationToken)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[32 * 1024];
        var line = new byte[MaximumLineBytes];
        var bytes = 0;
        var lines = 0;
        var length = 0;
        while (await input.ReadAsync(buffer, cancellationToken) is var read && read > 0)
        {
            bytes += read;
            if (bytes > MaximumBytes) return (null, BodyLimitMessage);
            hash.AppendData(buffer, 0, read);
            for (var index = 0; index < read; index++)
            {
                var value = buffer[index];
                if (value == (byte)'\n')
                {
                    if (++lines > MaximumLines) return (null, $"A combat log may contain at most {MaximumLines} lines.");
                    Translate(parser, line, length, lines == 1);
                    if (parser.LimitExceeded is { } refusal) return (null, refusal);
                    length = 0;
                }
                else if (length < line.Length) line[length++] = value;
                else return (null, $"A combat log line may not exceed {MaximumLineBytes} bytes.");
            }
        }

        // Treat an unterminated final line as truncated, even if the retained prefix looks plausible.
        if (length > 0 && lines == MaximumLines) return (null, $"A combat log may contain at most {MaximumLines} lines.");
        if (length != 0 || bytes == 0) parser.MarkPartial();
        var capture = parser.Finish(Convert.ToHexStringLower(hash.GetHashAndReset()));
        return parser.LimitExceeded is { } limit ? (null, limit) : (capture, null);
    }

    static void Translate(CombatLogParser parser, byte[] line, int length, bool first)
    {
        if (length > 0 && line[length - 1] == (byte)'\r') length--;
        var offset = first && line.AsSpan(0, length).StartsWith(Encoding.UTF8.Preamble) ? 3 : 0;
        try { parser.Read(_utf8.GetString(line, offset, length - offset)); }
        catch (DecoderFallbackException) { parser.BreakCoverage(); }
    }
}
