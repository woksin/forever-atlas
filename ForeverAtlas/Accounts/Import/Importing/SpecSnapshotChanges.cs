namespace ForeverAtlas.Accounts.Import.Importing;

/// <summary>A character's retained snapshot in the workspace's protected import index.</summary>
public record SpecSnapshotIndexEntry(CharacterId CharacterId, ExportedSpecSnapshot Snapshot);

internal static class SpecSnapshotChanges
{
    internal static SpecSnapshotIndexEntry[] From(
        IEnumerable<ExportedCharacter> characters, Func<ExportedCharacter, CharacterId> route, SpecSnapshotIndexEntry[]? retained)
    {
        var known = (retained ?? []).ToDictionary(entry => entry.CharacterId, entry => entry.Snapshot);
        return [.. characters.Where(character => character.Sections.SpecSnapshot is { } snapshot && snapshot.IsValid())
            .Select(character => new SpecSnapshotIndexEntry(route(character), character.Sections.SpecSnapshot!))
            .GroupBy(entry => entry.CharacterId)
            .Select(entries => entries.OrderByDescending(entry => entry.Snapshot.ObservedAt).First())
            .Where(entry => !known.TryGetValue(entry.CharacterId, out var prior) || entry.Snapshot.IsNewerChangeThan(prior))];
    }

    internal static SpecSnapshotIndexEntry[]? Apply(SpecSnapshotIndexEntry[]? current, SpecSnapshotIndexEntry[]? changes) =>
        changes is { Length: > 0 } ? [.. changes.Concat(current ?? []).DistinctBy(entry => entry.CharacterId)] : current;
}
