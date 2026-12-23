using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Sealing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_SealTimeCapsuleForLevel;

public class when_sealing_for_a_level
{
    readonly CapsuleWorkspace _workspace = new();

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public async Task should_refuse_an_unsupported_level(int level)
    {
        await using var scenario = Scenario();
        var result = await scenario.Execute(Command(level), TestContext.Current.CancellationToken);

        Assert.Contains(result.ValidationResults, error => error.ReasonDetail == "invalidLevel");
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task should_refuse_a_level_already_observed_including_linked_observations(bool inPlayedTime, bool linked)
    {
        var alias = linked ? CharacterId.New() : null;
        var source = alias ?? _workspace.CharacterId;
        await using var scenario = Scenario(alias);
        scenario.Given.ForEventSource(source).Events(Observed(_workspace.Id, inPlayedTime ? 59 : 60, CapsuleWorkspace.Now.AddMinutes(1)));
        if (inPlayedTime) scenario.Given.ForEventSource(source).Events(new PlayedTimeObserved(_workspace.Id, "fixture", Batch, new("fixture"), CapsuleWorkspace.Now,
            [new("level-observed", ProgressSnapshotReason.LevelUp, CapsuleWorkspace.Now, Level: 60)]));

        var result = await scenario.Execute(Command(60), TestContext.Current.CancellationToken);

        Assert.Contains(result.ValidationResults, error => error.ReasonDetail == "reachedLevel");
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_a_foreign_character()
    {
        await using var scenario = Scenario(observedWorkspace: WorkspaceId.New());
        var result = await scenario.Execute(Command(60), TestContext.Current.CancellationToken);

        Assert.Contains(result.ValidationResults, error => error.ReasonDetail == "missingCharacter");
    }

    [Fact]
    public async Task should_seal_for_only_the_chosen_character_and_level_even_without_an_observed_level()
    {
        await using var scenario = Scenario(unknownLevel: true);
        var result = await scenario.Execute(Command(60), TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        await scenario.ShouldHaveAppendedEvent<SealTimeCapsuleForLevel, TimeCapsuleSealed>(_workspace.Id, sealedCapsule =>
            sealedCapsule.Capsule.OpensOn == null && sealedCapsule.Capsule.LevelTarget!.CharacterId == _workspace.CharacterId &&
            sealedCapsule.Capsule.LevelTarget.Level == 60);
    }

    [Fact]
    public async Task should_not_seal_if_a_linked_observation_reaches_the_level_before_append()
    {
        var alias = CharacterId.New();
        await using var scenario = Scenario(alias);
        scenario.AppendConcurrently(alias, new PlayedTimeObserved(_workspace.Id, "fixture", Batch, new("fixture"), CapsuleWorkspace.Now,
            [new("level-observed", ProgressSnapshotReason.LevelUp, CapsuleWorkspace.Now, Level: 60)]));

        var result = await scenario.Execute(Command(60), TestContext.Current.CancellationToken);

        Assert.Contains(result.ValidationResults, error => error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");
        await scenario.ShouldNotHaveAppendedEvents();
    }

    CommandScenario<SealTimeCapsuleForLevel> Scenario(CharacterId? alias = null, bool unknownLevel = false, WorkspaceId? observedWorkspace = null)
    {
        var scenario = new CommandScenario<SealTimeCapsuleForLevel>();
        Guid[] ids = alias is null ? [_workspace.CharacterId.Value] : [_workspace.CharacterId.Value, alias.Value];
        scenario.Given.ForEventSource(_workspace.Id).Events(new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(Batch, ids));
        if (alias is not null)
            scenario.Given.ForEventSource(_workspace.Id).Events(new CharacterIdentitiesLinked(_workspace.CharacterId, alias));
        scenario.Given.ForEventSource(_workspace.CharacterId).Events(Observed(observedWorkspace ?? _workspace.Id, unknownLevel ? null : 59, CapsuleWorkspace.Now));
        return scenario;
    }

    ImportBatchId Batch => ImportBatchId.For(_workspace.Id, "initial");

    CharacterObserved Observed(WorkspaceId workspace, int? level, DateTimeOffset at) =>
        new(workspace, Batch, "fixture", "alt", "Willowmere", null, null, level, null, "eu", "forever", at, false);

    SealTimeCapsuleForLevel Command(int level) => new(_workspace.Id, new("A note"), _workspace.CharacterId, new(level));
}
