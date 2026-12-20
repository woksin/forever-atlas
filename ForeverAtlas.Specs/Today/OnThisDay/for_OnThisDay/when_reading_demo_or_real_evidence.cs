using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.Feats;
using ForeverAtlas.Today.OnThisDay;
using ForeverAtlas.Workspaces;
using Memories = ForeverAtlas.Today.OnThisDay.OnThisDay;

namespace ForeverAtlas.Specs.Today.OnThisDay.for_OnThisDay;

public class when_reading_demo_or_real_evidence : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_label_demo_results_and_use_only_the_selected_roster(bool demo)
    {
        var now = new DateTimeOffset(2026, 6, 14, 12, 0, 0, TimeSpan.Zero);
        var workspace = WorkspaceId.New();
        var character = Character(workspace, now, demo);
        var other = Character(workspace, now, !demo);
        var feat = new AtlasFeat(FeatId.Levels, FeatGroup.Progression, 10, [new(FeatMedal.Bronze, 10, now.AddMonths(-3), character.Id, null)]);
        var evidence = new OnThisDayEvidence([character, other], [Journey(character), Journey(other)],
            [Played(character), Played(other)], new(1, [feat], new(null, null), demo));
        var result = Memories.Build(evidence, demo, now, TimeZoneInfo.Utc);

        result.IsDemo.ShouldEqual(demo);
        result.Entries.Select(entry => (entry.Moment.Kind, entry.Moment.CharacterId)).ShouldEqual([
            (OnThisDayKind.FirstZoneVisit, character.Id), (OnThisDayKind.FeatEarned, character.Id), (OnThisDayKind.LevelReached, character.Id),
        ]);
    }

    static CharacterDetail Character(WorkspaceId workspace, DateTimeOffset at, bool demo) =>
        new(new(Guid.NewGuid()), workspace, "Fixture Mage", null, null, null, null, GameRegion.Unknown, GameRuleset.Unknown, at, demo, []);

    static CharacterJourney Journey(CharacterDetail character) =>
        new(character.Id, null, [new("zone", JourneyMomentKind.ZoneFirstVisited, character.LastObservedAt.AddMonths(-6), "Ashenvale", null, null)]);

    static CharacterPlayedTime Played(CharacterDetail character) =>
        new(character.Id, character.WorkspaceId, new("Fixture"), character.LastObservedAt,
            [new("level", ProgressSnapshotReason.LevelUp, character.LastObservedAt.AddMonths(-1), Level: 10)]);
}
