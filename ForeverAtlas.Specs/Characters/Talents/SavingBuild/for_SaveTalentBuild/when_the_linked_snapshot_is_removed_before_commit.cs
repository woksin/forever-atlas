using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Talents.SavingBuild.for_SaveTalentBuild;

public class when_the_linked_snapshot_is_removed_before_commit : Specification
{
    readonly CommandScenario<SaveTalentBuild> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _kept = CharacterId.New();
    readonly CharacterId _alias = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        var batch = ImportBatchId.For(_workspace, "initial");
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [_kept.Value, _alias.Value]), new CharacterIdentitiesLinked(_kept, _alias));
        _scenario.Given.ForEventSource(_kept).Events(
            new CharacterObserved(_workspace, batch, "account", "alt", "Alt", null, null, 60, null, "eu", "forever", observedAt, false),
            new TalentsObserved(batch, SectionCompleteness.Complete, observedAt, [], 0),
            new TalentBuildSaved(_workspace, new(new(Guid.NewGuid()), new("Other"), [])));
        _scenario.Given.ForEventSource(_alias).Events(new TalentsObserved(batch, SectionCompleteness.Complete, observedAt.AddMinutes(1),
            [new(1, "Arcane", 0, null, null, [new(1, "Focus", 1, 1, 0, 5)])], 1));
        _scenario.AppendConcurrently(_alias, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, _kept, new(Guid.NewGuid()), new("Planned"), [new(1, "Arcane", 1, "Focus", 1, 1, 1, 5)]));

    [Fact]
    public void should_refuse_the_stale_allocation_decision() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_build() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
