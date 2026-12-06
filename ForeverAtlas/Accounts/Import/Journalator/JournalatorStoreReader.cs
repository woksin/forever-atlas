using System.Globalization;
using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.Journalator;

/// <summary>Bounded reader for the LibSerialize wire format embedded in Archivist.</summary>
sealed class JournalatorStoreReader(ReadOnlyMemory<byte> data)
{
    const int MaxDepth = 16;
    const int MaxValues = 160_000;
    const int MaxTableEntries = JournalatorFile.MaxRows;
    const int MaxStringBytes = 64 * 1024;
    readonly List<LuaString> _strings = [];
    readonly List<LuaTable> _tables = [];
    int _offset;
    int _values;

    internal LuaTable? ReadStore()
    {
        if (ReadUnsigned(1) is not (1 or 2)) return null;
        var root = ReadValue(0) as LuaTable;
        return _offset == data.Length ? root : null;
    }

    LuaValue ReadValue(int depth)
    {
        if (depth > MaxDepth) throw new JournalatorArchiveLimitException($"A Journalator archive store exceeds the depth limit of {MaxDepth}.");
        if (++_values > MaxValues) throw new JournalatorArchiveLimitException($"A Journalator archive store contains more than {MaxValues} encoded values.");
        var tag = (int)ReadUnsigned(1);
        if ((tag & 1) != 0) return new LuaNumber((long)(tag >> 1));
        if ((tag & 3) == 2) return ReadInline(tag, depth);
        if ((tag & 7) == 4)
        {
            var number = (ReadUnsigned(1) << 4) | (uint)(tag >> 4);
            return new LuaNumber((tag & 8) == 0 ? number : -number);
        }

        var type = tag >> 3;
        return type < 14 ? ReadAtom(type) : ReadCollection(type, depth);
    }

    LuaValue ReadInline(int tag, int depth)
    {
        var count = tag >> 4;
        return ((tag >> 2) & 3) switch
        {
            0 => ReadString(count),
            1 => ReadTable(0, count, depth),
            2 => ReadTable(count, 0, depth),
            _ => ReadTable((count & 3) + 1, (count >> 2) + 1, depth)
        };
    }

    LuaValue ReadAtom(int type) => type switch
    {
        0 => LuaNil.Value,
        >= 1 and <= 8 => ReadInteger(type),
        9 => new LuaNumber(BitConverter.Int64BitsToDouble(ReadUnsigned(8))),
        10 or 11 => ReadFloatString(type == 11),
        _ => new LuaBoolean(type == 12)
    };

    LuaValue ReadCollection(int type, int depth) => type switch
    {
        <= 16 => ReadString(ReadCount(type - 13)),
        <= 19 => ReadTable(0, ReadCount(type - 16), depth),
        <= 22 => ReadTable(ReadCount(type - 19), 0, depth),
        <= 25 => ReadTable(ReadCount(type - 22), ReadCount(type - 22), depth),
        <= 28 => Reference(_strings, ReadCount(type - 25)),
        _ => Reference(_tables, ReadCount(type - 28))
    };

    LuaNumber ReadInteger(int type)
    {
        var width = ((type - 1) / 2) switch { 0 => 2, 1 => 3, 2 => 4, _ => 7 };
        var number = ReadUnsigned(width);
        return new LuaNumber(type % 2 == 0 ? -number : number);
    }

    LuaValue ReadFloatString(bool negative)
    {
        var text = Encoding.ASCII.GetString(Take(ReadCount(1)));
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? new LuaNumber(negative ? -value : value)
            : LuaNil.Value;
    }

    LuaTable ReadTable(int array, int map, int depth)
    {
        if (array + map > MaxTableEntries)
            throw new JournalatorArchiveLimitException($"A Journalator archive table contains more than {MaxTableEntries} entries.");
        if (array + 2 * map > data.Length - _offset) throw InvalidStore();
        var entries = new List<KeyValuePair<LuaValue, LuaValue>>(array + map);
        var table = new LuaTable(entries);
        _tables.Add(table);
        for (var i = 1; i <= array; i++) entries.Add(new(new LuaNumber((long)i), ReadValue(depth + 1)));
        for (var i = 0; i < map; i++) entries.Add(new(ReadValue(depth + 1), ReadValue(depth + 1)));
        return table;
    }

    LuaString ReadString(int length)
    {
        if (length > MaxStringBytes)
            throw new JournalatorArchiveLimitException($"A Journalator archive string exceeds {MaxStringBytes} bytes.");
        var value = new LuaString(Encoding.UTF8.GetString(Take(length)));
        if (length > 2) _strings.Add(value);
        return value;
    }

    static T Reference<T>(List<T> references, int index) => index > 0 && index <= references.Count ? references[index - 1] : throw InvalidStore();

    int ReadCount(int width) => (int)ReadUnsigned(width);

    long ReadUnsigned(int width)
    {
        long value = 0;
        foreach (var b in Take(width)) value = (value << 8) | b;
        return value;
    }

    ReadOnlySpan<byte> Take(int count)
    {
        if (count > data.Length - _offset) throw InvalidStore();
        var bytes = data.Span.Slice(_offset, count);
        _offset += count;
        return bytes;
    }

    static InvalidDataException InvalidStore() => new("Invalid Journalator store data.");
}
