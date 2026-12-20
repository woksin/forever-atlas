using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Instances.Recaps;

namespace ForeverAtlas.Specs.Progression.Instances.Splits.for_DungeonSplitGroup.given;

public class dungeon_runs : Specification
{
    protected static readonly DateTimeOffset _entry = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
    protected static readonly CharacterId _first = CharacterId.New();
    protected static readonly CharacterId _second = CharacterId.New();

    protected static InstanceRecapCard Run(CharacterId character, double? clearSeconds, string? name = "Test dungeon",
        RunEncounterObservation[]? encounters = null, int? deaths = null) => new(character, "Test character",
            new("entry-1", name, _entry, clearSeconds is { } seconds ? _entry.AddSeconds(seconds) : null, null, [], encounters ?? []),
            deaths, null);

    protected static RunEncounterObservation Encounter(int id, string phase, int seconds) => new(id, $"Boss {id}", phase, _entry.AddSeconds(seconds));
}
