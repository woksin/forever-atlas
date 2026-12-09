using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Characters.Journal.Adding.for_AddJournalNote;

public class when_adding_with_a_read_protection_ceiling : Specification
{
    [Theory]
    [InlineData("Off", true, true)]
    [InlineData("Measure", true, true)]
    [InlineData("On", true, true)]
    [InlineData("Off", false, true)]
    [InlineData("Off", true, false)]
    public async Task should_require_protection_only_after_ownership_when_linking_a_session(
        string maximumMode, bool hasLink, bool ownsCharacter)
    {
        await using var scenario = new CommandScenario<AddJournalNote>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var note = new JournalNoteId(Guid.NewGuid());
        var session = hasLink ? FarmSessionId.New() : null;
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (ownsCharacter)
        {
            scenario.Given.ForEventSource(workspace).Events(
                new WorkspaceImportIndexed(ImportBatchId.For(workspace, "initial"), [character.Value]));
        }
        if (session is not null)
        {
            scenario.Given.ForEventSource(session).Events(
                new FarmSessionStarted(workspace, character, FarmRouteCatalog.Routes[0].Id, FarmSessionSource.Manual, null));
        }

        var result = await scenario.Execute(new(workspace, note, character, new(new("A journal note"), [], session, null)),
            TestContext.Current.CancellationToken);

        result.ShouldBeAuthorized();
        if (!ownsCharacter)
        {
            result.ShouldNotHaveExceptions();
            result.ValidationResults.ShouldContain(error => error.Reason == ValidationResultReason.Rule && error.ReasonDetail == "character");
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else if (hasLink && maximumMode != "On")
        {
            result.ShouldBeValid();
            result.ShouldHaveExceptions();
            result.IsMissingHandler.ShouldBeFalse();
            result.IsRetryable.ShouldBeFalse();
            await scenario.ShouldNotHaveAppendedEvents();
        }
        else
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<AddJournalNote, JournalNoteAdded>(workspace,
                added => added.Id == note && added.Details.SessionId == session);
        }
    }
}
