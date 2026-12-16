using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Exits;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Agenda.Instances.Exits.for_InstanceExitEntry;

public class when_reading_observed_runs : Specification
{
    static readonly DateTimeOffset _entered = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _exited = _entered.AddMinutes(25);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly InMemoryReadModels _models = new();
    InstanceExitEntry[] _entries = [];

    void Establish() => _models.SetRows(
        Character(_workspace, new("completed", "Deadmines", _entered, _exited, null, [], []),
            new("entry-only", "Stockades", _entered, null, null, [], [])),
        Character(WorkspaceId.New(), new InstanceRecap("other-workspace", "Blackfathom Deeps", _entered, _exited, null, [], [])));

    async Task Because() => _entries = (await InstanceExitEntry.InstanceExitsInWorkspace(_workspace, _models)
        .FirstAsync().ToTask(TestContext.Current.CancellationToken)).ToArray();

    [Fact]
    public void should_count_the_reported_hourly_window_from_exit_not_entry()
    {
        var window = _entries.Single(entry => entry.RecordId == "completed").Window!;
        window.ExitedAt.ShouldEqual(_exited);
        window.EndsAt.ShouldEqual(new DateTimeOffset(2025, 12, 4, 13, 25, 0, TimeSpan.Zero));
        window.Rule.EntriesPerHour.ShouldEqual(10);
        window.Rule.SourceUrl.ShouldEqual("https://github.com/KadmaiDev/AltsForever/blob/21735c9fa6f7463d38864c19f980a8fa17f1706e/README.md");
    }

    [Fact]
    public void should_not_infer_a_clock_for_an_entry_without_an_exit() =>
        _entries.Single(entry => entry.RecordId == "entry-only").Window.ShouldBeNull();

    [Fact]
    public void should_not_return_runs_from_another_workspace() =>
        _entries.Select(entry => entry.RecordId).ShouldNotContain("other-workspace");

    static CharacterDetail Character(WorkspaceId workspace, params InstanceRecap[] rows) => new(
        CharacterId.New(), workspace, "Fixture Mage", null, null, null, null,
        GameRegion.Unknown, GameRuleset.Unknown, _exited, false, [])
    {
        InstanceRecaps = new(1, _exited, rows)
    };
}
