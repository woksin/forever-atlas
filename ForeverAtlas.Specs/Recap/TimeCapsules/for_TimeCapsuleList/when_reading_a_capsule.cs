using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Listing;
using ForeverAtlas.Specs.Infrastructure;
using Microsoft.Extensions.Time.Testing;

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

        var read = CapsuleReads.Present(capsule, null, CapsuleWorkspace.Now);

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

        Assert.Null(CapsuleReads.Present(capsule, null, justBeforeMidnight).Row.Note);
        Assert.Equal(PrivateNote, CapsuleReads.Present(capsule, null, justBeforeMidnight.AddMinutes(1)).Row.Note);
    }

    [Theory]
    [InlineData(null, null, false, false)]
    [InlineData(59, 59, false, false)]
    [InlineData(59, 60, true, true)]
    [InlineData(60, null, true, false)]
    public void should_reveal_the_note_only_when_the_level_is_observed(int? rosterLevel, int? playedLevel, bool open, bool recent)
    {
        var played = playedLevel is { } level ? _workspace.Played(level, CapsuleWorkspace.Now) : null;
        var roster = new CapsuleRoster(_workspace.Contents);
        var read = CapsuleReads.Present(LevelCapsule(_workspace.CharacterId),
            roster.Evidence(_workspace.CharacterId, _ => new(_workspace.Character(rosterLevel), played)), CapsuleWorkspace.Now);

        Assert.Equal(60, read.Row.Level);
        Assert.Equal(open ? PrivateNote : null, read.Row.Note);
        Assert.Equal(open, read.Row.IsOpen);
        Assert.Equal(recent, read.RecentlyOpened);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_not_turn_a_later_import_into_a_recent_opening(bool dated)
    {
        var capsule = LevelCapsule(_workspace.CharacterId);
        var roster = new CapsuleRoster(_workspace.Contents);
        var played = dated ? _workspace.Played(60, CapsuleWorkspace.Now) : null;
        var later = CapsuleWorkspace.Now.AddMonths(1);
        var recent = CapsuleReads.Present(capsule, roster.Evidence(_workspace.CharacterId, _ => new(_workspace.Character(60), played)), CapsuleWorkspace.Now);
        var imported = CapsuleReads.Present(capsule,
            roster.Evidence(_workspace.CharacterId, _ => new(_workspace.Character(60) with { LastObservedAt = later }, played)), later);

        Assert.Equal(dated, recent.RecentlyOpened);
        Assert.Equal(PrivateNote, imported.Row.Note);
        Assert.False(imported.RecentlyOpened);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_stay_sealed_after_archiving_or_linking_until_the_level_is_observed(bool linked)
    {
        var models = new InMemoryReadModels();
        var kept = linked ? CharacterId.New() : _workspace.CharacterId;
        var original = _workspace.Character(58) with { RetiredAt = CapsuleWorkspace.Now };
        var current = linked ? _workspace.Character(59) with { Id = kept } : original;
        var contents = linked
            ? _workspace.Contents with { IdentityRoutes = [new(_workspace.CharacterId.Value, kept.Value)], CharacterIds = [_workspace.CharacterId.Value, kept.Value] }
            : _workspace.Contents;
        models.SetRows(contents);
        models.SetRows(new TimeCapsuleBook(_workspace.Id, [LevelCapsule(_workspace.CharacterId)]));
        models.SetRows(linked ? [original, current] : new[] { current });
        var results = new List<CapsuleRow>();
        using var subscription = TimeCapsuleList.TimeCapsulesInWorkspace(_workspace.Id, models, new FakeTimeProvider(CapsuleWorkspace.Now))
            .Subscribe(answer => results.Add(Assert.Single(answer.Capsules)));

        Assert.Null(Assert.Single(results).Note);
        models.SetRows(linked ? [original, current with { LastObservedAt = CapsuleWorkspace.Now.AddMinutes(1) }] : new[] { current with { LastObservedAt = CapsuleWorkspace.Now.AddMinutes(1) } });
        Assert.Single(results); // A new observation with the same displayed state is not a list update.
        models.SetRows(linked ? [original, current with { Level = 60 }] : new[] { current with { Level = 60 } });

        Assert.Equal(2, results.Count);
        Assert.Equal(PrivateNote, results[^1].Note);
        Assert.False(results[^1].CharacterRemoved);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_only_reveal_the_note_when_a_restore_has_established_the_identity_is_missing(bool restoredWithoutCharacter)
    {
        var capsule = LevelCapsule(restoredWithoutCharacter ? null : _workspace.CharacterId);
        var roster = new CapsuleRoster(_workspace.Contents with { CharacterIds = [] });
        var read = CapsuleReads.Present(capsule, roster.Evidence(_workspace.CharacterId, _ => new(_workspace.Character(60), null)), CapsuleWorkspace.Now);

        Assert.Equal(restoredWithoutCharacter, read.Row.CharacterRemoved);
        Assert.Equal(restoredWithoutCharacter ? PrivateNote : null, read.Row.Note);
        Assert.False(read.RecentlyOpened);
    }

    static TimeCapsule LevelCapsule(CharacterId? character) => new(new(Guid.NewGuid()), new(PrivateNote), null, new(character, "Willowmere", 60));
}
