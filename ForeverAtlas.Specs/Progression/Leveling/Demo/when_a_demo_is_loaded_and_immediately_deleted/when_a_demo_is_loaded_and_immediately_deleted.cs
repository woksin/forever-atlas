using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing.ReadModels;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.DependencyInjection;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Specs.Progression.Leveling.Demo.when_a_demo_is_loaded_and_immediately_deleted;

public class when_a_demo_is_loaded_and_immediately_deleted : Specification
{
    readonly CommandScenario<LoadDemoWorkspace> _load = new();
    readonly ReadModelScenario<LevelingTargetBook> _targets = new();
    readonly List<AppendedEvent[]> _loadCommits = [];
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _load.Clock(new DateTimeOffset(2031, 5, 4, 23, 30, 0, TimeSpan.Zero));
        _load.PinGeneratedValue("id", _workspace);
        _load.Services.AddSingleton<IInstancesOf<IDemoSeed>>(new KnownInstancesOf<IDemoSeed>(all_demo_seeds.Create()));
    }

    async Task Because()
    {
        using (var commits = _load.EventLog.AppendOperations.Subscribe(batch =>
            _loadCommits.Add([.. batch.Where(entry => entry.Result.IsSuccess).Select(entry => entry.Event)])))
        {
            _result = await _load.Execute(new());
        }

        // The workspace only becomes deletable once the load commits. Record deletion at that first opportunity.
        (await _load.EventLog.Append(_workspace, new WorkspaceDeleted())).IsSuccess.ShouldBeTrue();
        await _targets.ProcessAppendedEvents(await _load.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, _workspace));
    }

    void Destroy()
    {
        _targets.Dispose();
        _load.Dispose();
    }

    [Fact]
    public void should_load_the_demo() => _result.ShouldBeSuccessful();

    [Fact]
    public void should_commit_all_reference_targets_on_the_new_workspace_source_with_its_creation()
    {
        var batch = _loadCommits.Single(commit => commit.Any(entry => entry.Content is WorkspaceCreated or LevelingTargetSet));
        batch.ShouldContain(entry => entry.Content is WorkspaceCreated { IsDemo: true } && entry.Context.EventSourceId == (EventSourceId)_workspace);
        batch.Where(entry => entry.Content is LevelingTargetSet)
            .Select(entry => (entry.Context.EventSourceId, (LevelingTargetSet)entry.Content)).ToArray()
            .ShouldEqual([OnWorkspace(Ember, 26), OnWorkspace("demo-quill", 15), OnWorkspace(Aster, 40)]);
    }

    [Fact]
    public void should_not_recreate_the_target_book_after_deletion() => _targets.ShouldHaveNoReadModel(_workspace);

    (EventSourceId, LevelingTargetSet) OnWorkspace(string key, int level) =>
        (_workspace, new(_workspace, new(CharacterId.For(_workspace, Alias, key), level, "2031-05-18")));
}
