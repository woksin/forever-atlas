using ForeverAtlas.Content.Fixture;

namespace ForeverAtlas.Content.Corrections;

/// <summary>
/// The original fixture value of a catalog field, shown beside an accepted override. Corrections never write here.
/// </summary>
public static class FixtureCatalogValues
{
    public const string NameField = "name";

    /// <summary>Whether the target is a row of the fixture catalogs (items, recipes, professions, farm routes, progression content).</summary>
    public static bool Exists(ContentSubject target) => ContentFixture.Names.ContainsKey(target);

    /// <summary>The fixture value of a field, or null when the fixture does not carry that field.</summary>
    public static string? Original(ContentSubject target, string fieldKey) =>
        fieldKey == NameField && ContentFixture.Names.TryGetValue(target, out var name) ? name : null;
}
