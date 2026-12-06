using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_normalizing_seeded_fixture_mutations : Specification
{
    [Theory]
    [InlineData(474)]
    [InlineData(2026)]
    public async Task should_return_bounded_exports_or_validation_failures(int seed)
    {
        var fixture = SavedVariablesMutations.Fixture();
        var invalidTimestamp = fixture.Replace("exportedAt = 1764849600,", "exportedAt = 9223372036854775807,", StringComparison.Ordinal);
        var accepted = 0;
        var rejected = 0;
        foreach (var content in SavedVariablesMutations.Seeded(fixture, seed).Append(invalidTimestamp))
        {
            var parsed = await SavedVariablesMutations.WithinBudget(() => LuaDataParser.Parse(content, LuaParseLimits.Default));
            if (parsed.Values is not { } assignments) continue;

            var result = await SavedVariablesMutations.WithinBudget(() => ForeverAtlasSavedVariablesNormalizer.Normalize(assignments));
            if (result.AccountExport is not { } export)
            {
                rejected++;
                (result.Errors.Count > 0).ShouldBeTrue();
                continue;
            }
            accepted++;
            result.Errors.ShouldBeEmpty();
            (export.Characters.Count() is >= 1 and <= 200).ShouldBeTrue();
            export.Characters.All(character => (character.Sections.Bags?.Items?.Count() ?? 0) <= 5000).ShouldBeTrue();
        }
        (accepted > 0 && rejected > 0).ShouldBeTrue();
    }

    [Theory]
    [InlineData("characters", 201)]
    [InlineData("sections", 129)]
    [InlineData("items", 5001)]
    public async Task should_not_return_a_partial_export_when_a_collection_exceeds_its_limit(string table, int entries)
    {
        var fixture = SavedVariablesMutations.Fixture();
        var marker = $"{table} = {{";
        var index = fixture.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        var extra = string.Concat(Enumerable.Range(10, entries).Select(key => table == "items" ? $"[{key}] = {{}}," : $"extra{key} = {{}},"));
        var content = fixture.Insert(index, extra);
        var parsed = await SavedVariablesMutations.WithinBudget(() => LuaDataParser.Parse(content, LuaParseLimits.Default));
        parsed.Values.ShouldNotBeNull();
        var result = await SavedVariablesMutations.WithinBudget(() => ForeverAtlasSavedVariablesNormalizer.Normalize(parsed.Values!));
        (result.AccountExport is null, result.Errors.Count > 0).ShouldEqual((true, true));
    }
}
