using System.Text.Json;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Listing;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_TimeCapsuleList;

public class when_reading_a_capsule
{
    readonly CapsuleWorkspace _workspace = new();
    const string PrivateNote = "Private capsule fixture";

    [Theory]
    [InlineData(1, false, false)]
    [InlineData(0, true, true)]
    [InlineData(-7, true, false)]
    public void should_reveal_the_note_only_on_or_after_the_opening_date(int days, bool open, bool recent)
    {
        var date = CapsuleWorkspace.Today.AddDays(days);
        var capsule = new TimeCapsule(new(Guid.NewGuid()), new(PrivateNote), date, null);

        var read = CapsuleReads.Present(capsule, new(_workspace.Contents, null, null), CapsuleWorkspace.Now);

        Assert.Equal(date, read.Row.OpensOn);
        Assert.Equal(open, read.Row.IsOpen);
        var response = JsonSerializer.SerializeToElement(new TimeCapsuleList([read.Row]), JsonSerializerOptions.Web);
        Assert.Equal(open, response.GetProperty("capsules")[0].TryGetProperty("note", out var note));
        if (open) Assert.Equal(PrivateNote, note.GetString());
        Assert.Equal(recent, read.RecentlyOpened);
    }

    [Fact]
    public void should_use_the_date_boundary_in_the_zone_in_which_the_capsule_was_sealed()
    {
        var capsule = new TimeCapsule(new(Guid.NewGuid()), new(PrivateNote), CapsuleWorkspace.Today, null, "America/Los_Angeles");
        var justBeforeMidnight = new DateTimeOffset(2031, 5, 15, 6, 59, 0, TimeSpan.Zero);

        Assert.Null(CapsuleReads.Present(capsule, new(_workspace.Contents, null, null), justBeforeMidnight).Row.Note);
        Assert.Equal(PrivateNote, CapsuleReads.Present(capsule, new(_workspace.Contents, null, null), justBeforeMidnight.AddMinutes(1)).Row.Note);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(59, 59, false)]
    [InlineData(59, 60, true)]
    [InlineData(60, null, true)]
    public void should_reveal_the_note_only_when_the_level_is_observed(int? rosterLevel, int? playedLevel, bool open)
    {
        var capsule = new TimeCapsule(new(Guid.NewGuid()), new(PrivateNote), null, new(_workspace.CharacterId, "Willowmere", 60));
        var played = playedLevel is { } level ? _workspace.Played(level, CapsuleWorkspace.Now) : null;

        var read = CapsuleReads.Present(capsule, new(_workspace.Contents, _workspace.Character(rosterLevel), played), CapsuleWorkspace.Now);

        Assert.Equal(60, read.Row.Level);
        Assert.Equal(open, read.Row.IsOpen);
        Assert.Equal(open ? PrivateNote : null, read.Row.Note);
        Assert.Equal(open, read.RecentlyOpened);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_keep_the_note_readable_when_the_character_leaves(bool retired)
    {
        var capsule = new TimeCapsule(new(Guid.NewGuid()), new(PrivateNote), null, new(_workspace.CharacterId, "Willowmere", 60));
        var character = retired ? _workspace.Character(59) with { RetiredAt = CapsuleWorkspace.Now } : null;
        var contents = retired ? _workspace.Contents : _workspace.Contents with { CharacterIds = [] };

        var read = CapsuleReads.Present(capsule, new(contents, character, null), CapsuleWorkspace.Now);

        Assert.True(read.Row.CharacterRemoved);
        Assert.True(read.Row.IsOpen);
        Assert.Equal(PrivateNote, read.Row.Note);
        Assert.False(read.RecentlyOpened);
    }
}
