using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_the_schema_is_not_supported : Specification
{
    NormalizationResult _normalized = null!;

    void Because() => _normalized = ForeverAtlasSavedVariablesNormalizer.Normalize(
        LuaDataParser.Parse("ForeverAtlasDB = {schema=2}", LuaParseLimits.Default).Values!);

    [Fact]
    public void should_refuse_to_produce_a_canonical_export() => _normalized.AccountExport.ShouldBeNull();

    [Fact]
    public void should_report_a_normalization_error() => _normalized.Errors.Count.ShouldEqual(1);
}
