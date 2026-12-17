using Cratis.Chronicle.Events;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Domain = ForeverAtlas.Farming.Routes;

namespace ForeverAtlas.Farming.Routes.SavingAuthored;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-route-history-restored")]
public record FarmRouteHistoryRestored(FarmRouteHistoryRestored.AuthoredFarmRoute Route)
{
    public CreatureLevelRange[]? CreatureLevelRanges { get; init; }

    internal static FarmRouteHistoryRestored From(Domain.AuthoredFarmRoute route)
    {
        var ranges = new List<CreatureLevelRange>();
        foreach (var version in route.Versions)
            if (version.Definition is { CreatureLevelMin: { } min, CreatureLevelMax: { } max })
                ranges.Add(new(version.Id, min, max));

        return new(new AuthoredFarmRoute(route.Id, route.CurrentVersionId,
            [.. route.Versions.Select(version => new FarmRouteVersion(version.Id, FarmRouteDefinition.From(version.Definition)))]))
        {
            CreatureLevelRanges = ranges.Count == 0 ? null : [.. ranges]
        };
    }

    internal Domain.AuthoredFarmRoute ToAuthoredRoute() => new(Route.Id, Route.CurrentVersionId, [.. Route.Versions.Select(ToAuthoredVersion)]);

    Domain.FarmRouteVersion ToAuthoredVersion(FarmRouteVersion version)
    {
        var range = CreatureLevelRanges?.FirstOrDefault(entry => entry.VersionId == version.Id);
        return new(version.Id, version.Definition.ToDefinition(range));
    }

    public record CreatureLevelRange(Guid VersionId, int Min, int Max);

    // Freeze the original shapes and schema titles. Chronicle 19.237.3 cannot evolve properties within array items.
    public record AuthoredFarmRoute(Guid Id, Guid? CurrentVersionId, FarmRouteVersion[] Versions);

    public record FarmRouteVersion(Guid Id, FarmRouteDefinition Definition);

    public record FarmRouteDefinition(string Name, string GameBuild, string Start, string End, string[] Zones, string[] Waypoints,
        int? RequiredLevel, string? Gear, string? Spec, string? Professions, string? Prerequisites, int? LockoutCap,
        int? EstimatedMinutes, string? RiskNotes, FarmRouteCandidate? Candidate)
    {
        internal static FarmRouteDefinition From(Domain.FarmRouteDefinition definition) => new(
            definition.Name, definition.GameBuild, definition.Start, definition.End, definition.Zones, definition.Waypoints,
            definition.RequiredLevel, definition.Gear, definition.Spec, definition.Professions, definition.Prerequisites,
            definition.LockoutCap, definition.EstimatedMinutes, definition.RiskNotes,
            definition.Candidate is { } candidate ? new(candidate.Source, candidate.MeasuredOn, candidate.CopperPerHour, candidate.Conditions) : null);

        internal Domain.FarmRouteDefinition ToDefinition(CreatureLevelRange? range) => new(
            Name, GameBuild, Start, End, Zones, Waypoints, RequiredLevel, Gear, Spec, Professions, Prerequisites, LockoutCap,
            EstimatedMinutes, RiskNotes, Candidate is { } candidate ? new(candidate.Source, candidate.MeasuredOn, candidate.CopperPerHour, candidate.Conditions) : null)
        {
            CreatureLevelMin = range?.Min,
            CreatureLevelMax = range?.Max
        };
    }

    public record FarmRouteCandidate(string Source, string MeasuredOn, long? CopperPerHour, string? Conditions);
}
