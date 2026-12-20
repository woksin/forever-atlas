using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Wrap = ForeverAtlas.Progression.Instances.RaidNightWrap.RaidNightWrap;

namespace ForeverAtlas.Specs.Progression.Instances.RaidNightWrap;

public class when_reading_a_demo_workspace : Specification
{
    [Fact]
    public async Task should_not_show_a_wrap_even_if_raid_data_exists()
    {
        var workspace = WorkspaceId.New();
        var raider = CharacterId.New();
        var entry = DateTimeOffset.UnixEpoch.AddDays(1);
        var models = new InMemoryReadModels();
        models.SetRows(new WorkspaceContents(workspace, false, [raider.Value], [], IsDemo: true));
        models.SetRows(new CharacterDetail(raider, workspace, "Test raider", null, null, null, null, "EU", "PvE", entry, false, []));
        models.SetRows(new RaidAttendanceEvidence(raider, workspace, null, [new(entry, new("Test raid", null, null, null), "entry-1")]));

        var result = await Wrap.RaidNightWrapInWorkspace(workspace, "UTC", models, TimeProvider.System, [])
            .Timeout(TimeSpan.FromSeconds(5)).FirstAsync().ToTask(TestContext.Current.CancellationToken);

        result.ShouldBeEmpty();
    }
}
