using System.IO.Compression;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.Journalator;

/// <summary>Reads Journalator's Archivist v1 stores as data, never as Lua programs.</summary>
static class JournalatorArchive
{
    const string PrintAlphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789()";
    const int MaxStores = 128;
    const int MaxStoreBytes = 1024 * 1024;
    const int MaxExpandedBytes = 16 * MaxStoreBytes;

    internal static (LuaTable[] Stores, int Skipped) Read(LuaValue archive)
    {
        if (Field(archive, "internalVersion") is not LuaNumber { Integer: 1 } ||
            Field(Field(archive, "stores"), "SometimesLocked") is not LuaTable stores)
        {
            return ([], 1);
        }

        var result = new List<LuaTable>();
        var skipped = 0;
        var remaining = MaxExpandedBytes;
        foreach (var store in stores.Entries.Take(MaxStores))
        {
            if (store.Key is not LuaString key || !key.Value.StartsWith("Logs-", StringComparison.Ordinal)) continue;
            var root = Field(store.Value, "version") is LuaNumber { Integer: 1 } && Field(store.Value, "data") is LuaString data
                ? DecodeStore(data.Value, ref remaining)
                : null;
            if (root is null) skipped++;
            else result.Add(root);
        }
        return ([.. result], skipped + Math.Max(0, stores.Entries.Count - MaxStores));
    }

    static LuaTable? DecodeStore(string data, ref int remaining)
    {
        if (remaining <= 0 || data.Length == 0 || data.Length % 4 == 1) return null;
        var packed = new byte[data.Length * 6 / 8];
        var bits = 0;
        var buffer = 0;
        var index = 0;
        foreach (var character in data)
        {
            var digit = PrintAlphabet.IndexOf(character);
            if (digit < 0) return null;
            buffer |= digit << bits;
            bits += 6;
            if (bits < 8) continue;
            packed[index++] = (byte)buffer;
            buffer >>= 8;
            bits -= 8;
        }
        if (buffer != 0) return null;

        try
        {
            using var source = new MemoryStream(packed);
            using var inflate = new DeflateStream(source, CompressionMode.Decompress);
            using var expanded = new MemoryStream();
            Span<byte> chunk = stackalloc byte[8192];
            int length;
            while ((length = inflate.Read(chunk)) > 0)
            {
                remaining -= length;
                if (remaining < 0 || expanded.Length + length > MaxStoreBytes) return null;
                expanded.Write(chunk[..length]);
            }
            return new JournalatorStoreReader(expanded.GetBuffer().AsMemory(0, (int)expanded.Length)).ReadStore();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    static LuaValue Field(LuaValue value, string key) => value is LuaTable table && table.TryGetField(key, out var field) ? field : LuaNil.Value;
}
