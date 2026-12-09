using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_parsing_seeded_fixture_mutations : Specification
{
    [Theory]
    [InlineData(474)]
    [InlineData(2026)]
    public async Task should_return_only_typed_errors_or_bounded_literal_data(int seed)
    {
        var limits = LuaParseLimits.Default;
        var fixture = SavedVariablesMutations.Fixture();
        var accepted = 0;
        var rejected = 0;
        foreach (var content in SavedVariablesMutations.Seeded(fixture, seed))
        {
            var result = await SavedVariablesMutations.WithinBudget(() => LuaDataParser.Parse(content, limits));
            if (result.Values is { } assignments)
            {
                accepted++;
                result.Error.ShouldBeNull();
                var entries = assignments.Count + assignments.Values.Sum(value => CountEntries(value, limits, 1));
                (entries <= limits.MaxEntries && entries * 2 <= limits.MaxNodes).ShouldBeTrue();
                assignments.Keys.All(key => Encoding.UTF8.GetByteCount(key) <= limits.MaxStringBytes).ShouldBeTrue();
            }
            else
            {
                rejected++;
                (result.Error is { Line: > 0, Column: > 0 } error && Enum.IsDefined(error.Reason)).ShouldBeTrue();
            }
        }
        (accepted > 0 && rejected > 0).ShouldBeTrue();
    }

    [Theory]
    [InlineData(12, 1000, LuaParseErrorReason.TooManyTableEntries)]
    [InlineData(1000, 16, LuaParseErrorReason.TooManyNodes)]
    public async Task should_charge_entries_even_when_duplicate_keys_have_the_same_value(int tableEntries, int nodes, LuaParseErrorReason reason)
    {
        var content = "DuplicateRows = {" + string.Concat(Enumerable.Repeat("repeated = 1,", 13)) + "}";
        var limits = LuaParseLimits.Default with { MaxEntriesPerTable = tableEntries, MaxNodes = nodes };
        var result = await SavedVariablesMutations.WithinBudget(() => LuaDataParser.Parse(content, limits));
        (result.Values is null, result.Error?.Reason).ShouldEqual((true, (LuaParseErrorReason?)reason));
    }

    static int CountEntries(LuaValue value, LuaParseLimits limits, int depth)
    {
        if (value is LuaString text) (Encoding.UTF8.GetByteCount(text.Value) <= limits.MaxStringBytes).ShouldBeTrue();
        if (value is not LuaTable table) return 0;
        (depth <= limits.MaxDepth && table.Entries.Count <= limits.MaxEntriesPerTable).ShouldBeTrue();
        return table.Entries.Count + table.Entries.Sum(entry => CountEntries(entry.Key, limits, depth + 1) + CountEntries(entry.Value, limits, depth + 1));
    }
}
