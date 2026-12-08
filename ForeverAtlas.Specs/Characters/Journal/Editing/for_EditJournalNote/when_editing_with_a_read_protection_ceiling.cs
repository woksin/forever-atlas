using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Characters.Journal.Editing.for_EditJournalNote;

public class when_editing_with_a_read_protection_ceiling : Specification
{
    public enum LinkChange
    {
        Replace,
        Retain,
        Remove
    }

    [Theory]
    [InlineData("Off", LinkChange.Replace)]
    [InlineData("Measure", LinkChange.Replace)]
    [InlineData("On", LinkChange.Replace)]
    [InlineData("Off", LinkChange.Retain)]
    [InlineData("Measure", LinkChange.Remove)]
    public async Task should_require_protection_only_when_acquiring_a_different_session(string maximumMode, LinkChange change)
    {
        await using var scenario = new CommandScenario<EditJournalNote>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var note = new JournalNoteId(Guid.NewGuid());
        var originalSession = FarmSessionId.New();
        var replacementSession = FarmSessionId.New();
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceImportIndexed(ImportBatchId.For(workspace, "initial"), [character.Value]),
            new JournalNoteAdded(note, character, new(new("Original note"), [], originalSession, null)));
        if (change == LinkChange.Replace)
        {
            scenario.Given.ForEventSource(replacementSession).Events(
                new FarmSessionStarted(workspace, character, FarmRouteCatalog.Routes[0].Id, FarmSessionSource.Manual, null));
        }
        var requestedSession = change switch
        {
            LinkChange.Replace => replacementSession,
            LinkChange.Retain => originalSession,
            _ => null
        };
        var details = new JournalNoteDetails(new("Updated note"), [], requestedSession, null);
        var result = await scenario.Execute(new(workspace, note, details), TestContext.Current.CancellationToken);

        if (change == LinkChange.Replace && maximumMode != "On")
        {
            result.ShouldBeAuthorized();
            result.ShouldBeValid();
            result.ShouldHaveExceptions();
            result.IsMissingHandler.ShouldBeFalse();
            result.IsRetryable.ShouldBeFalse();
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<EditJournalNote, JournalNoteEdited>(workspace,
                edited => edited.Id == note && edited.Details.Text == details.Text && edited.Details.SessionId == requestedSession);
        }
    }
}
