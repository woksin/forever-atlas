using System.Text;
using System.Text.Json;

namespace ForeverAtlas.Infrastructure.Http;

internal static class BoundedHttpResponse
{
    internal static async Task<JsonDocument> ReadJson(HttpContent content, int maxBytes, int maxDepth, CancellationToken cancellationToken)
    {
        RequireContentType(content, type => type.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
            (type.StartsWith("application/", StringComparison.OrdinalIgnoreCase) && type.EndsWith("+json", StringComparison.OrdinalIgnoreCase)));
        await using var body = await OpenBody(content, maxBytes, cancellationToken);
        return await JsonDocument.ParseAsync(new LimitedReadStream(body, maxBytes),
            new JsonDocumentOptions { MaxDepth = maxDepth, AllowDuplicateProperties = false }, cancellationToken);
    }

    internal static async Task<string> ReadPlainText(HttpContent content, int maxBytes, CancellationToken cancellationToken)
    {
        RequireContentType(content, type => type.Equals("text/plain", StringComparison.OrdinalIgnoreCase));
        await using var body = await OpenBody(content, maxBytes, cancellationToken);
        using var reader = new StreamReader(new LimitedReadStream(body, maxBytes), new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: false);
        try
        {
            return await reader.ReadToEndAsync(cancellationToken);
        }
        catch (DecoderFallbackException)
        {
            throw new InvalidDataException("The HTTP response is not valid UTF-8.");
        }
    }

    static void RequireContentType(HttpContent content, Func<string, bool> isExpected)
    {
        var contentType = content.Headers.ContentType;
        if (contentType?.MediaType is not { } type || !isExpected(type) || !IsUtf8(contentType.CharSet))
        {
            throw new InvalidDataException("The HTTP response has an unexpected content type.");
        }
    }

    static bool IsUtf8(string? charset) => charset is null || charset.Trim('"').Equals("utf-8", StringComparison.OrdinalIgnoreCase);

    static Task<Stream> OpenBody(HttpContent content, int maxBytes, CancellationToken cancellationToken) =>
        content.Headers.ContentLength > maxBytes
            ? throw TooLarge()
            : content.ReadAsStreamAsync(cancellationToken);

    static InvalidDataException TooLarge() => new("The HTTP response exceeded the size limit.");

    // The caller owns the underlying body. Only return bytes within budget, even without Content-Length.
    sealed class LimitedReadStream(Stream body, int maxBytes) : Stream
    {
        long _remaining = maxBytes;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override int Read(Span<byte> buffer) => Count(body.Read(buffer[..ReadSize(buffer.Length)]));

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await body.ReadAsync(buffer[..ReadSize(buffer.Length)], cancellationToken));

        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        // Read one extra byte at the boundary to distinguish an exact fit from a truncated response.
        int ReadSize(int requested) => (int)Math.Min(requested, _remaining + 1);

        int Count(int read)
        {
            if (read > _remaining) throw TooLarge();
            _remaining -= read;
            return read;
        }
    }
}
