using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Professions.Pace;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Charts;

public class when_reading_progress_history : Specification
{
    static readonly DateTimeOffset _start = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly WorkspaceId _otherWorkspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly CharacterId _outside = CharacterId.New();
    readonly InMemoryReadModels _models = new();

    [Theory]
    [InlineData("level")]
    [InlineData("reputation")]
    [InlineData("profession")]
    public async Task should_return_three_ordered_observations_from_the_workspace(string series)
    {
        _models.SetRows(
            new CharacterDetail(_character, _workspace, "Juniper", "Mage", "Human", 10, "Alliance", "EU", "PvE", _start, false, [])
            {
                ProfessionSkillLines = new(SectionCompleteness.Partial, _start, [new("Alchemy", "Professions", 10, 300)])
            },
            new CharacterDetail(_outside, _otherWorkspace, "Aster", "Mage", "Human", 9, "Alliance", "EU", "PvE", _start, false, []) { LinkedInto = _character });
        _models.SetRows(new CharacterDirectoryEntry(_character, _workspace, "Juniper", "Mage", "Human", 10, "Alliance", "EU", "PvE", _start, false));
        var observations = new[] { (At: _start.AddDays(2), Value: 8), (At: _start, Value: 4), (At: _start.AddDays(1), Value: 5) };
        var points = series switch
        {
            "level" => await Level(observations),
            "reputation" => await Reputation(observations),
            _ => await Profession(observations)
        };

        points.ShouldEqual(observations.OrderBy(point => point.At).Select(point => (point.At, (int?)point.Value)).ToArray());
    }

    async Task<(DateTimeOffset At, int? Value)[]> Level((DateTimeOffset At, int Value)[] observations)
    {
        _models.SetRows(
            new CharacterPlayedTime(_character, _workspace, new("account"), _start,
                observations.Select(point => new ObservedProgressSnapshot(point.Value.ToString(), ProgressSnapshotReason.Login, point.At, Level: point.Value))),
            new CharacterPlayedTime(_character, _otherWorkspace, new("account"), _start,
                [new("outside", ProgressSnapshotReason.Login, _start.AddDays(3), Level: 9)]));
        _models.SetRows(new CharacterJourney(_outside, null, [new("outside", JourneyMomentKind.LevelReached, _start.AddDays(3), null, 9, null)]));

        var result = await LevelingEta.LevelingEtaForCharacter(_workspace, _character, _models).FirstAsync().ToTask(TestContext.Current.CancellationToken);
        return [.. result.Single().LevelHistory.Select(point => (point.At, point.Value))];
    }

    async Task<(DateTimeOffset At, int? Value)[]> Reputation((DateTimeOffset At, int Value)[] observations)
    {
        _models.SetRows(
            new ReputationObservationHistory(_character, [.. observations.Select(point => new ReputationSnapshot(point.At, [new(1, (ReputationStanding)point.Value, null, null)]))]),
            new ReputationObservationHistory(_outside, [new(_start.AddDays(3), [new(1, ReputationStanding.Exalted, null, null)])]));

        var result = await ReputationTrend.ReputationTrendsForCharacter(_workspace, _character, _models).FirstAsync().ToTask(TestContext.Current.CancellationToken);
        return [.. result.Select(point => (point.At, (int?)point.Ranks.Single().Standing))];
    }

    async Task<(DateTimeOffset At, int? Value)[]> Profession((DateTimeOffset At, int Value)[] observations)
    {
        _models.SetRows(
            new ProfessionObservationHistory(_character, _workspace, [], [.. observations.Select(point => new ProfessionSkillSnapshot(point.At, [new("alchemy", "Alchemy", point.Value)]))]),
            new ProfessionObservationHistory(_character, _otherWorkspace, [], [new(_start.AddDays(3), [new("alchemy", "Alchemy", 9)])]));

        var result = await SkillPace.SkillPaceForWorkspace(_workspace, _models).FirstAsync().ToTask(TestContext.Current.CancellationToken);
        return [.. result.Single().Professions.Single().Readings.Select(point => (point.At, point.Value))];
    }
}
