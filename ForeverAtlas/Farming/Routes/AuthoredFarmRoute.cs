using System.Globalization;

namespace ForeverAtlas.Farming.Routes;

/// <summary>A claim to test, not a result measured by this workspace.</summary>
public record FarmRouteCandidate(string Source, string MeasuredOn, long? CopperPerHour, string? Conditions)
{
    internal bool IsValid() => FarmRouteDefinition.RequiredText(Source, 240) &&
        DateOnly.TryParseExact(MeasuredOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) &&
        CopperPerHour is null or >= 0 and <= 9_007_199_254_740_991 && FarmRouteDefinition.OptionalText(Conditions, 500);
}

/// <summary>One immutable, player-authored route definition. Positions are ordered text markers, not executable waypoints.</summary>
public record FarmRouteDefinition(string Name, string GameBuild, string Start, string End, string[] Zones, string[] Waypoints,
    int? RequiredLevel, string? Gear, string? Spec, string? Professions, string? Prerequisites, int? LockoutCap,
    int? EstimatedMinutes, string? RiskNotes, FarmRouteCandidate? Candidate)
{
    public const int MaximumZones = 20;
    public const int MaximumWaypoints = 50;

    public int? CreatureLevelMin { get; init; }

    public int? CreatureLevelMax { get; init; }

    internal bool IsValid() => RequiredText(Name, 80) && RequiredText(GameBuild, 80) && RequiredText(Start, 160) && RequiredText(End, 160) &&
        Zones is { Length: <= MaximumZones } && Zones.All(zone => RequiredText(zone, 80)) &&
        Waypoints is { Length: <= MaximumWaypoints } && Waypoints.All(point => RequiredText(point, 160)) && Zones.Length + Waypoints.Length > 0 &&
        RequiredLevel is null or > 0 and <= 255 && LockoutCap is null or > 0 and <= 1000 && EstimatedMinutes is null or > 0 and <= 10_080 &&
        OptionalText(Gear, 240) && OptionalText(Spec, 160) && OptionalText(Professions, 240) && OptionalText(Prerequisites, 500) &&
        OptionalText(RiskNotes, 500) && (Candidate is null || Candidate.IsValid()) && HasValidCreatureLevelRange();

    internal bool HasValidCreatureLevelRange() => (CreatureLevelMin, CreatureLevelMax) switch
    {
        (null, null) => true,
        (>= 1 and <= 255, >= 1 and <= 255) => CreatureLevelMin <= CreatureLevelMax,
        _ => false
    };

    internal FarmRouteDefinition Normalized() => this with
    {
        Name = Name.Trim(), GameBuild = GameBuild.Trim(), Start = Start.Trim(), End = End.Trim(),
        Zones = Zones.Select(zone => zone.Trim()).ToArray(), Waypoints = Waypoints.Select(point => point.Trim()).ToArray(),
        Gear = Trim(Gear), Spec = Trim(Spec), Professions = Trim(Professions), Prerequisites = Trim(Prerequisites), RiskNotes = Trim(RiskNotes),
        Candidate = Candidate is { } candidate ? candidate with { Source = candidate.Source.Trim(), Conditions = Trim(candidate.Conditions) } : null
    };

    internal bool SameAs(FarmRouteDefinition other) => Zones.SequenceEqual(other.Zones) && Waypoints.SequenceEqual(other.Waypoints) &&
        (this with { Zones = other.Zones, Waypoints = other.Waypoints }) == other;

    internal static bool RequiredText(string? value, int max) => !string.IsNullOrWhiteSpace(value) && OptionalText(value, max);

    internal static bool OptionalText(string? value, int max) => value is null ||
        (value.Length <= max && !value.Any(character => char.IsControl(character) && character is not '\r' and not '\n' and not '\t'));

    static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public record FarmRouteVersion(Guid Id, FarmRouteDefinition Definition);

public record AuthoredFarmRoute(Guid Id, Guid? CurrentVersionId, FarmRouteVersion[] Versions)
{
    public const int MaximumVersions = 20;

    internal bool IsValid() => Id != Guid.Empty && Versions is { Length: > 0 and <= MaximumVersions } &&
        Versions.All(version => version is { Id: var id, Definition: { } definition } && id != Guid.Empty && definition.IsValid()) &&
        Versions.DistinctBy(version => version.Id).Count() == Versions.Length &&
        (CurrentVersionId is null || Versions.Any(version => version.Id == CurrentVersionId));

    internal AuthoredFarmRoute Normalized() => this with
    {
        Versions = [.. Versions.Select(version => version with { Definition = version.Definition.Normalized() })]
    };
}
