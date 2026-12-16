using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

static class ObservationIdentifier
{
    internal static Guid For(string kind, WorkspaceId workspaceId, params string[] parts) => Hash(kind, workspaceId, parts);

    internal static Guid ForSource(string kind, params string[] parts) => Hash(kind, null, parts);

    static Guid Hash(string kind, WorkspaceId? workspaceId, string[] parts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        if (workspaceId is not null) hash.AppendData(workspaceId.Value.ToByteArray(bigEndian: true));
        Append(hash, kind);
        foreach (var part in parts)
        {
            Append(hash, part);
        }

        var bytes = hash.GetHashAndReset().AsSpan(0, 16);
        // RFC 9562 custom UUID (version 8), with the standard UUID variant.
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x80);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    static void Append(IncrementalHash hash, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        hash.AppendData(length);
        hash.AppendData(bytes);
    }
}
