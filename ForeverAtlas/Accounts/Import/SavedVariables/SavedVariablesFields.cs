using ForeverAtlas.Accounts.Import.Importing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

sealed class SavedVariablesFields(LuaTable table, string path, List<string> warnings)
{
    const int MaximumWarnings = 100;
    readonly int _rawEntryCount = table.Entries.Count;
    readonly Dictionary<LuaValue, LuaValue> _remaining = FieldsFrom(table);

    internal void RequireChildEntryLimit(string field, int maximum)
    {
        if (_remaining.TryGetValue(new LuaString(field), out var value) && value is LuaTable child && child.Entries.Count > maximum)
            throw Invalid(field, FormattableString.Invariant($"must contain no more than {maximum} entries"));
    }

    internal void RequireEntryLimit(int maximum)
    {
        if (_rawEntryCount > maximum)
            throw new InvalidSavedVariablesException(FormattableString.Invariant($"{path} must contain no more than {maximum} entries."));
    }

    internal string Text(string field) => OptionalText(field) is { } value && !string.IsNullOrWhiteSpace(value)
        ? value
        : throw Shape(field, "must be a nonempty string", "string", Actual(field) == "string" ? "differentShape" : Actual(field));

    internal string? OptionalText(string field) => Take(field) switch
    {
        LuaNil => null,
        LuaString value => value.Value,
        _ => throw Shape(field, "must be a string", "string", Actual(field))
    };

    internal bool? OptionalBoolean(string field) => Take(field) switch
    {
        LuaNil => null,
        LuaBoolean value => value.Value,
        _ => throw Shape(field, "must be a boolean", "boolean", Actual(field))
    };

    internal long Integer(string field) => OptionalInteger(field) ?? throw Shape(field, "must be an integer", "integer", Actual(field));

    internal long? OptionalInteger(string field) => Take(field) switch
    {
        LuaNil => null,
        LuaNumber { Integer: { } value } => value,
        _ => throw Shape(field, "must be an integer", "integer", Actual(field))
    };

    // A client reading is optional evidence; a malformed value is not a failed snapshot.
    internal bool? ObservedBoolean(string field) => Take(field) is LuaBoolean value ? value.Value : null;

    internal long? ObservedNonnegativeInteger(string field) => Take(field) is LuaNumber { Integer: >= 0 and var value } ? value : null;

    internal double? OptionalNumber(string field) => Take(field) switch
    {
        LuaNil => null,
        LuaNumber { Integer: { } value } => value,
        LuaNumber { Fractional: { } value } => value,
        _ => throw Shape(field, "must be a number", "number", Actual(field))
    };

    internal long? OptionalPositiveInteger(string field) => OptionalInteger(field) switch
    {
        null => null,
        > 0 and var value => value,
        _ => throw Invalid(field, "must be a positive integer when present")
    };

    internal int PositiveInt32(string field) => Int32(field) is var value && value > 0
        ? value
        : throw Invalid(field, "must be a positive integer");

    internal int Int32(string field) => OptionalInt32(field) ?? throw Shape(field, "must be an integer", "integer", Actual(field));

    internal int? OptionalInt32(string field) => OptionalInteger(field) switch
    {
        null => null,
        >= int.MinValue and <= int.MaxValue and var value => (int)value,
        _ => throw Invalid(field, "is outside the supported integer range")
    };

    internal DateTimeOffset Timestamp(string field) => OptionalTimestamp(field) ?? throw Shape(field, "must be Unix seconds", "integer", "missing");

    internal SavedVariablesFields? OptionalObject(string field) => Take(field) switch
    {
        LuaNil => null,
        LuaTable value => new(value, $"{path}.{field}", warnings),
        _ => throw Shape(field, "must be a table", "table", Actual(field))
    };

    internal Dictionary<string, SavedVariablesFields> Characters()
    {
        var characters = OptionalObject("characters") ?? throw Invalid("characters", "must be a table");
        if (characters._remaining.Count is < 1 or > 200)
        {
            throw Invalid("characters", "must contain 1 to 200 characters");
        }

        var result = new Dictionary<string, SavedVariablesFields>(StringComparer.Ordinal);
        foreach (var entry in characters._remaining)
        {
            if (entry.Key is not LuaString key || string.IsNullOrWhiteSpace(key.Value) || entry.Value is not LuaTable value)
            {
                throw Invalid("characters", "must use nonempty strings as keys and tables as values");
            }

            var index = result.Count + 1;
            result.Add(key.Value, new(value, $"{path}.characters[{index}]", warnings));
        }

        return result;
    }

    internal T? Section<T>(string field, Func<SavedVariablesFields, SectionCompleteness, DateTimeOffset?, T?> normalize)
        where T : class
    {
        var section = OptionalObject(field);
        if (section is null)
        {
            return null;
        }

        var completeness = section.Text("completeness") switch
        {
            "unknown" => SectionCompleteness.Unknown,
            "partial" => SectionCompleteness.Partial,
            "complete" => SectionCompleteness.Complete,
            _ => throw section.Invalid("completeness", "must be unknown, partial or complete")
        };

        var observedAt = completeness == SectionCompleteness.Complete
            ? section.Timestamp("observedAt")
            : section.OptionalTimestamp("observedAt");
        var value = normalize(section, completeness, observedAt);
        section.WarnAboutUnknownFields();
        return value;
    }

    internal T[]? Array<T>(string field, Func<SavedVariablesFields, T> transform, int maxEntries = ImportAccountExportValidator.MaximumSectionRows, bool warnAboutUnknownFields = true) =>
        IndexedRows(field, (_, fields) => transform(fields), maxEntries, warnAboutUnknownFields);

    internal T[]? IndexedRows<T>(string field, Func<long, SavedVariablesFields, T> transform, int maxEntries, bool warnAboutUnknownFields = true)
    {
        var array = OptionalObject(field);
        if (array is null)
        {
            return null;
        }

        if (array._remaining.Count > maxEntries)
        {
            throw Invalid(field, FormattableString.Invariant($"must contain no more than {maxEntries} entries"));
        }

        var items = new SortedDictionary<long, LuaTable>();
        foreach (var entry in array._remaining)
        {
            if (entry.Key is not LuaNumber { Integer: > 0 and var index } || entry.Value is not LuaTable value)
            {
                throw Shape(field, "must contain only tables indexed by positive integers", "tableRows", "differentShape");
            }

            items.Add(index, value);
        }

        return items.Select((entry, index) =>
        {
            var reader = new SavedVariablesFields(entry.Value, $"{path}.{field}[{index + 1}]", warnings);
            var item = transform(entry.Key, reader);
            if (warnAboutUnknownFields) reader.WarnAboutUnknownFields();
            return item;
        }).ToArray();
    }

    internal SavedVariablesFields? TableOrNull(string field) => Take(field) is LuaTable value
        ? new(value, $"{path}.{field}", warnings)
        : null;

    // Optional evidence can retain usable rows without making malformed rows or over-count arrays fatal.
    internal T[] BoundedRows<T>(string field, Func<SavedVariablesFields, T?> transform, int maximum) where T : class =>
        BoundedRowsOrNull(field, transform, maximum) ?? [];

    internal T[]? BoundedRowsOrNull<T>(string field, Func<SavedVariablesFields, T?> transform, int maximum) where T : class
    {
        if (TableOrNull(field) is not { } array) return null;

        var rows = new SortedDictionary<long, LuaTable>();
        foreach (var entry in array._remaining)
        {
            if (entry.Key is LuaNumber { Integer: > 0 and var index } && entry.Value is LuaTable value)
                rows[index] = value;
        }
        if (rows.Count == 0 && array._remaining.Count != 0) return null;

        return rows.Values.Take(maximum).Select((value, index) =>
        {
            var row = new SavedVariablesFields(value, $"{path}.{field}[{index + 1}]", warnings);
            var item = transform(row);
            row.WarnAboutUnknownFields();
            return item;
        }).OfType<T>().ToArray();
    }

    internal int[]? Integers(string field, int maximum = ImportAccountExportValidator.MaximumQuestRows)
    {
        var array = OptionalObject(field);
        if (array is null)
        {
            return null;
        }

        if (array._remaining.Count > maximum)
        {
            throw Invalid(field, $"must contain no more than {maximum} entries");
        }

        var items = new SortedDictionary<long, int>();
        foreach (var entry in array._remaining)
        {
            if (entry.Key is not LuaNumber { Integer: > 0 and var index } ||
                entry.Value is not LuaNumber { Integer: >= 0 and <= int.MaxValue and var value })
            {
                throw Shape(field, "must contain only nonnegative integers indexed by positive integers", "integerRows", "differentShape");
            }

            items.Add(index, (int)value);
        }

        return [.. items.Values];
    }

    internal KeyValuePair<string, decimal>[]? NamedNumbers(string field, int maximum, int bound)
    {
        var map = OptionalObject(field);
        if (map is null)
        {
            return null;
        }
        if (map._remaining.Count > maximum)
        {
            throw Invalid(field, $"must contain no more than {maximum} entries");
        }

        return [.. map._remaining.Select(entry => entry is { Key: LuaString key, Value: LuaNumber number }
            ? KeyValuePair.Create(key.Value, ReadBoundedNumber(number))
            : throw Shape(field, "must map string keys to numbers", "numberRows", "differentShape"))];

        decimal ReadBoundedNumber(LuaNumber number)
        {
            if (number.Integer is { } integer && integer >= -bound && integer <= bound) return integer;
            if (number.Fractional is { } fraction && fraction >= -bound && fraction <= bound) return (decimal)fraction;
            throw Invalid(field, $"must contain numbers between {-bound} and {bound}");
        }
    }

    internal void Ignore(string field) => Take(field);

    internal void WarnAboutUnknownFields()
    {
        if (_remaining.Count == 0 || warnings.Count > MaximumWarnings)
        {
            return;
        }

        // Do not expose arbitrary addon keys (such as player identifiers) in diagnostics.
        warnings.Add(warnings.Count == MaximumWarnings ? "Additional unknown fields were ignored." : $"Ignored unknown fields in {path}.");
    }

    string Actual(string field) => table.TryGetField(field, out var value) ? LayoutShape.TypeOf(value) : "missing";

    internal InvalidSavedVariablesException Shape(string field, string explanation, string expected, string actual) =>
        new($"{path}.{field} {explanation}.", new(System.Text.RegularExpressions.Regex.Replace($"{path}.{field}", @"\[[0-9]+\]", "[*]"), expected, actual));

    internal InvalidSavedVariablesException Invalid(string field, string explanation) => new($"{path}.{field} {explanation}.");

    internal DateTimeOffset? OptionalTimestamp(string field)
    {
        var timestamp = OptionalInteger(field);
        if (timestamp is null)
        {
            return null;
        }

        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(timestamp.Value);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw Invalid(field, "is outside the supported Unix timestamp range");
        }
    }

    internal LuaValue Take(string field) => _remaining.Remove(new LuaString(field), out var value) ? value : LuaNil.Value;

    static Dictionary<LuaValue, LuaValue> FieldsFrom(LuaTable source)
    {
        var values = new Dictionary<LuaValue, LuaValue>();
        foreach (var entry in source.Entries)
        {
            if (entry.Value is LuaNil)
            {
                values.Remove(entry.Key);
            }
            else
            {
                values[entry.Key] = entry.Value;
            }
        }

        return values;
    }
}
