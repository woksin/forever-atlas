using ForeverAtlas.Localization;
using ForeverAtlas.Today.Advice;

namespace ForeverAtlas.Farming.Routes;

public record FarmRoute(
    FarmRouteId Id,
    string Name,
    string Activity,
    string Area,
    int? RequiredLevel,
    int EstimatedMinutes,
    long PriorCopperPerHour,
    string PriorSource,
    EvidenceNote RiskNote)
{
    public string Risks => RiskNote.Text;
}

/// <summary>
/// Synthetic route catalog. Routes, areas and benchmarks are invented placeholders that stand in for a
/// licensed or player-authored catalog; every benchmark is an unverified candidate to test.
/// </summary>
public static class FarmRouteCatalog
{
    public const string Version = "synthetic-fixture-1";

    const string Source = "Synthetic fixture benchmark, not measured";

    public static readonly IReadOnlyList<FarmRoute> Routes =
    [
        new("sample-hollow-mine-loop", "Sample: Hollow Mine loop", "Gathering route", "Sample Highlands", 20, 30, 180000, Source, AdviceNotes.HollowMineRisk()),
        new("sample-marsh-herb-circuit", "Sample: Marsh herb circuit", "Gathering route", "Sample Marsh", 30, 40, 240000, Source, AdviceNotes.MarshHerbRisk()),
        new("sample-sunken-hall-solo", "Sample: Sunken Hall solo clear", "Solo dungeon", "Sample Depths", 50, 35, 320000, Source, AdviceNotes.SunkenHallRisk()),
        new("sample-coast-fishing", "Sample: Coast fishing pools", "Fishing", "Sample Coast", 10, 45, 120000, Source, AdviceNotes.CoastFishingRisk()),
        new("sample-ridge-hide-farm", "Sample: Ridge hide farm", "Open-world mobs", "Sample Ridge", 40, 30, 210000, Source, AdviceNotes.RidgeHideRisk()),
        new("sample-ember-mote-grind", "Sample: Ember mote grind", "Open-world mobs", "Sample Caldera", 55, 60, 450000, Source, AdviceNotes.EmberMoteRisk())
    ];

    static readonly Dictionary<FarmRouteId, FarmRoute> _byId = Routes.ToDictionary(route => route.Id);

    public static FarmRoute? Find(FarmRouteId? id) => id is null ? null : _byId.GetValueOrDefault(id);
}
