using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Identity.Linking.for_LinkCharacterIdentities;

public class when_the_alias_is_removed_before_commit : Specification
{
    readonly CommandScenario<LinkCharacterIdentities> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _kept = CharacterId.New();
    readonly CharacterId _alias = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var batch = ImportBatchId.For(_workspace, "initial");
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [_kept.Value, _alias.Value]));
        _scenario.Given.ForEventSource(_kept).Events(
            new CharacterObserved(_workspace, batch, "account", "kept", "Kept", null, null, 60, null, "eu", "forever", observedAt, false));
        _scenario.Given.ForEventSource(_alias).Events(
            new CharacterObserved(_workspace, batch, "account", "alias", "Alias", null, null, 60, null, "eu", "forever", observedAt, false));
        _scenario.AppendConcurrently(_alias, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _kept, _alias));

    [Fact]
    public void should_refuse_the_stale_link() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_a_link() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
