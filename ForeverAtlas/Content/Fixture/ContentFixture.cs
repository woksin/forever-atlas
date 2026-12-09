using ForeverAtlas.Content.Impact;

namespace ForeverAtlas.Content.Fixture;

/// <summary>
/// Synthetic subjects and calendar shared by the content fixture and the price fixture.
/// Nothing here describes the real game: every key starts with <c>fixture:</c> and every name says "Fixture".
/// </summary>
public static class ContentFixture
{
    /// <summary>The fixture series change level every this many hours (28 days), counted from the Unix epoch.</summary>
    public const long ShiftPeriodHours = 672;

    public const string Scope = "Fixture";

    public static readonly ContentSubject HerbA = Item("herb-a");
    public static readonly ContentSubject PotionA = Item("potion-a");
    public static readonly ContentSubject OreB = Item("ore-b");
    public static readonly ContentSubject BarB = Item("bar-b");
    public static readonly ContentSubject ClothC = Item("cloth-c");
    public static readonly ContentSubject RecipePotionA = new(ContentSubjectKind.Recipe, "fixture:recipe:potion-a");
    public static readonly ContentSubject RecipeBarB = new(ContentSubjectKind.Recipe, "fixture:recipe:bar-b");
    public static readonly ContentSubject Brewing = new(ContentSubjectKind.Profession, "fixture:profession:brewing");
    public static readonly ContentSubject Smelting = new(ContentSubjectKind.Profession, "fixture:profession:smelting");
    public static readonly ContentSubject HerbRouteA = new(ContentSubjectKind.Activity, "fixture:activity:herb-route-a");
    public static readonly ContentSubject MineRouteB = new(ContentSubjectKind.Activity, "fixture:activity:mine-route-b");
    public static readonly ContentSubject EncounterWing1 = new(ContentSubjectKind.Activity, "fixture:activity:encounter-wing-1");
    public static readonly ContentSubject Wing1 = new(ContentSubjectKind.ContentKey, "fixture:content:wing-1");

    public static readonly IReadOnlyDictionary<ContentSubject, string> Names = new Dictionary<ContentSubject, string>
    {
        [HerbA] = "Fixture herb A",
        [PotionA] = "Fixture potion A",
        [OreB] = "Fixture ore B",
        [BarB] = "Fixture bar B",
        [ClothC] = "Fixture cloth C",
        [RecipePotionA] = "Fixture recipe: potion A",
        [RecipeBarB] = "Fixture recipe: bar B",
        [Brewing] = "Fixture profession: brewing",
        [Smelting] = "Fixture profession: smelting",
        [HerbRouteA] = "Fixture farm: herb route A",
        [MineRouteB] = "Fixture farm: mine route B",
        [EncounterWing1] = "Fixture encounter: wing 1",
        [Wing1] = "Fixture content: wing 1"
    };

    public static readonly IReadOnlyList<ContentImpactRelation> Relations =
    [
        new(HerbA, RecipePotionA, ImpactRelationKind.InputOf),
        new(RecipePotionA, PotionA, ImpactRelationKind.Produces),
        new(RecipePotionA, Brewing, ImpactRelationKind.PartOfProfession),
        new(HerbA, HerbRouteA, ImpactRelationKind.ObtainedFrom),
        new(HerbRouteA, HerbA, ImpactRelationKind.Yields),
        new(Wing1, EncounterWing1, ImpactRelationKind.Unlocks),
        new(EncounterWing1, PotionA, ImpactRelationKind.Consumes),
        new(OreB, RecipeBarB, ImpactRelationKind.InputOf),
        new(RecipeBarB, BarB, ImpactRelationKind.Produces),
        new(RecipeBarB, Smelting, ImpactRelationKind.PartOfProfession),
        new(OreB, MineRouteB, ImpactRelationKind.ObtainedFrom),
        new(MineRouteB, OreB, ImpactRelationKind.Yields)
    ];

    /// <summary>
    /// The hour index (hours since the Unix epoch) of the most recent fixture level shift at or before the instant.
    /// </summary>
    /// <param name="instant">The instant to look back from.</param>
    /// <returns>The hour index of the shift.</returns>
    public static long ShiftHourAtOrBefore(DateTimeOffset instant) =>
        instant.ToUnixTimeSeconds() / 3600 / ShiftPeriodHours * ShiftPeriodHours;

    public static DateTimeOffset InstantOfHour(long hourIndex) => DateTimeOffset.FromUnixTimeSeconds(hourIndex * 3600);

    static ContentSubject Item(string name) => new(ContentSubjectKind.Item, $"fixture:item:{name}");
}
