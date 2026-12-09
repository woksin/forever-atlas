using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>The last distinct reading of the active spec or loadout and the points the client reported.</summary>
public record ExportedSpecSnapshot(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    [property: JsonRequired] DateTimeOffset ObservedAt,
    string? Name,
    SpecTreePoints[] PointsByTree,
    [property: JsonRequired] bool Unverified)
{
    public const int MaximumTrees = 8;
    public const int MaximumNameBytes = 128;

    internal bool IsValid() => Unverified && Completeness == SectionCompleteness.Partial && ObservedAt > DateTimeOffset.UnixEpoch &&
        (Name is null || ExportedTalents.IsPlainText(Name, MaximumNameBytes)) && HasValidPoints() &&
        (Name is not null || PointsByTree.Any(tree => tree.Points.HasValue));

    internal bool IsNewerChangeThan(ExportedSpecSnapshot retained) => ObservedAt > retained.ObservedAt &&
        (Name != retained.Name || !PointsByTree.SequenceEqual(retained.PointsByTree));

    bool HasValidPoints() => PointsByTree is { Length: <= MaximumTrees } &&
        PointsByTree.Select((tree, index) => tree is { Points: null or >= 0 } && tree.Index == index + 1).All(valid => valid);
}

/// <summary>One client tree, in client order; a missing point count is not a zero.</summary>
public record SpecTreePoints(int Index, int? Points);
