using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Journal.Adding.for_AddJournalNote;

public class when_the_linked_session_is_removed_before_commit : Specification
{
    readonly CommandScenario<AddJournalNote> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly FarmSessionId _session = FarmSessionId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceImportIndexed(ImportBatchId.For(_workspace, "initial"), [_character.Value]));
        _scenario.Given.ForEventSource(_session).Events(
            new FarmSessionStarted(_workspace, _character, FarmRouteCatalog.Routes[0].Id, FarmSessionSource.Manual, null),
            new FarmSessionEndedWithoutValuation());
        _scenario.AppendConcurrently(_session, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, new(Guid.NewGuid()), _character, new(new("A session note"), [], _session, null)));

    [Fact]
    public void should_reject_the_stale_link() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_note() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
