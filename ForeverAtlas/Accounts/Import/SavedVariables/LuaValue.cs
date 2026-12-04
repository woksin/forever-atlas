namespace ForeverAtlas.Accounts.Import.SavedVariables;

public abstract record LuaValue;

public sealed record LuaNil : LuaValue
{
    public static readonly LuaNil Value = new();
}

public sealed record LuaBoolean(bool Value) : LuaValue;

public sealed record LuaNumber : LuaValue
{
    public LuaNumber(long value) => Integer = value;

    public LuaNumber(double value) => Fractional = value;

    public long? Integer { get; }

    public double? Fractional { get; }
}

public sealed record LuaString(string Value) : LuaValue;

public sealed record LuaTable(IReadOnlyList<KeyValuePair<LuaValue, LuaValue>> Entries) : LuaValue
{
    public bool TryGetField(string name, out LuaValue value)
    {
        for (var index = Entries.Count - 1; index >= 0; index--)
        {
            if (Entries[index].Key is LuaString key && key.Value == name)
            {
                value = Entries[index].Value;
                return true;
            }
        }

        value = LuaNil.Value;
        return false;
    }
}
