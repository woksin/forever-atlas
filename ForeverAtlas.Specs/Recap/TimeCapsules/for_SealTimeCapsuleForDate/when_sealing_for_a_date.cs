using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Sealing;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_SealTimeCapsuleForDate;

public class when_sealing_for_a_date
{
    readonly CapsuleWorkspace _workspace = new();
    readonly FakeTimeProvider _clock = new(CapsuleWorkspace.Now);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(null)]
    public void should_refuse_a_target_that_is_not_a_future_date(int? days)
    {
        var result = new SealTimeCapsuleForDate(_workspace.Id, new("A note"), days is { } value ? CapsuleWorkspace.Today.AddDays(value) : null, "UTC")
            .Handle(_workspace.Contents, null, _clock);

        Assert.Equal("futureDate", result.AsT1.ReasonDetail);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void should_refuse_a_closed_or_demo_workspace(bool deleted, bool demo)
    {
        var result = Command("A note").Handle(_workspace.Contents with { IsDeleted = deleted, IsDemo = demo }, null, _clock);

        Assert.Equal("inactiveWorkspace", result.AsT1.ReasonDetail);
    }

    [Theory]
    [InlineData(" ", 1)]
    [InlineData("x", 1001)]
    public void should_refuse_a_blank_or_oversized_note(string unit, int count)
    {
        var result = Command(string.Concat(Enumerable.Repeat(unit, count))).Handle(_workspace.Contents, null, _clock);

        Assert.Equal("invalidNote", result.AsT1.ReasonDetail);
    }

    [Fact]
    public void should_refuse_to_overfill_the_book()
    {
        var sealedCapsule = Command("A note").Handle(_workspace.Contents, null, _clock).AsT0.Capsule;
        var book = new TimeCapsuleBook(_workspace.Id, [.. Enumerable.Range(0, 100).Select(_ => sealedCapsule with { Id = new(Guid.NewGuid()) })]);

        var result = Command("A note").Handle(_workspace.Contents, book, _clock);

        Assert.Equal("capsuleLimit", result.AsT1.ReasonDetail);
    }

    [Fact]
    public void should_seal_the_trimmed_note_for_only_the_chosen_date()
    {
        var capsule = Command("  A note  ").Handle(_workspace.Contents, null, _clock).AsT0.Capsule;

        Assert.Equal("A note", capsule.Note.Value);
        Assert.Equal(new DateOnly(2031, 5, 16), capsule.OpensOn);
        Assert.Null(capsule.LevelTarget);
    }

    SealTimeCapsuleForDate Command(string note) => new(_workspace.Id, new(note), CapsuleWorkspace.Today.AddDays(1), "UTC");
}
