using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Observing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.Lockouts.for_CharacterObservedLockouts;

public class when_a_partial_list_follows_a_complete_one : Specification
{
    static readonly DateTimeOffset _first = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    CharacterObservedLockouts _result = null!;

    static ObservedLockout Row(string name, DateTimeOffset resetsAt) => new(name, 1, "Normal", true, false, true, resetsAt);

    void Because()
    {
        var current = new CharacterObservedLockouts(new(Guid.NewGuid()), new(Guid.NewGuid()), "forever-atlas-addon", SectionCompleteness.Complete, _first,
            [Row("Molten Core", _first.AddDays(3)), Row("Onyxia's Lair", _first.AddDays(2))]);
        _result = CharacterObservedLockouts.Reduce(
            new LockoutsObserved(new(Guid.NewGuid()), "forever-atlas-addon", SectionCompleteness.Partial, _first.AddHours(1), [Row("Molten Core", _first.AddDays(4))]), current)!;
    }

    [Fact]
    public void should_take_the_newer_reset_for_a_repeated_instance() =>
        _result.Instances.Single(row => row.Name == "Molten Core").ResetsAt.ShouldEqual(_first.AddDays(4));

    [Fact]
    public void should_keep_instances_the_partial_list_did_not_repeat() =>
        _result.Instances.Select(row => row.Name).Contains("Onyxia's Lair").ShouldBeTrue();
}
