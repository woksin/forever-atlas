using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.DataStore;

/// <summary>Effective literal Lua fields. The last assignment to a key wins and nil removes it.</summary>
sealed class DataStoreTable(LuaTable table)
{
    internal IReadOnlyDictionary<LuaValue, LuaValue> Values { get; } = Read(table);

    internal LuaValue? At(long index) => Values.GetValueOrDefault(new LuaNumber(index));
    internal LuaValue? Field(string key) => Values.GetValueOrDefault(new LuaString(key));
    internal DataStoreTable? AtTable(long index) => AsTable(At(index));
    internal DataStoreTable? Table(string key) => AsTable(Field(key));
    internal long? Integer(string key) => (Field(key) as LuaNumber)?.Integer;

    internal static int? PositiveInt(LuaValue? value) => value is LuaNumber { Integer: long number } && number is > 0 and <= int.MaxValue
        ? (int)number
        : null;

    internal IEnumerable<LuaValue> Rows(int maximum)
    {
        if (Values.Count > maximum || Values.Keys.Any(key => PositiveInt(key) is null))
        {
            throw new InvalidSavedVariablesException("A DataStore section has too many rows or invalid row indexes.");
        }
        return Values.OrderBy(pair => ((LuaNumber)pair.Key).Integer).Select(pair => pair.Value);
    }

    internal static DataStoreTable? AsTable(LuaValue? value) => value switch
    {
        null => null,
        LuaTable table => new(table),
        _ => throw new InvalidSavedVariablesException("A DataStore section does not use the expected table layout."),
    };

    static Dictionary<LuaValue, LuaValue> Read(LuaTable source)
    {
        var values = new Dictionary<LuaValue, LuaValue>();
        foreach (var (key, value) in source.Entries)
        {
            if (value is LuaNil) values.Remove(key);
            else values[key] = value;
        }
        return values;
    }
}
