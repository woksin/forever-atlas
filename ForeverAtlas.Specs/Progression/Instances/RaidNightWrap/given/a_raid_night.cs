using ForeverAtlas.Progression.Instances.RaidNightCost;

namespace ForeverAtlas.Specs.Progression.Instances.RaidNightWrap.given;

public class a_raid_night : Specification
{
    protected static readonly DateTimeOffset _entry = new(2026, 12, 10, 19, 0, 0, TimeSpan.Zero);
    protected RaidNightCostReading _night = null!;

    void Establish() => _night = new(new(Guid.NewGuid()), new("Test raider"), new("2026-12-10"),
        [new("Test raid", null, _entry)], null, [], null, new(200, 200), _entry, null, null, null, [], null, null, null, null);
}
