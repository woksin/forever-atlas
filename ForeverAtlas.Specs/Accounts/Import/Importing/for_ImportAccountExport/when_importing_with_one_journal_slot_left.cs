using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.for_ImportAccountExport;

public class when_importing_with_one_journal_slot_left
{
    [Fact]
    public async Task should_record_other_observations_and_retry_skipped_notes_from_the_same_batch()
    {
        await using var scenario = new CommandScenario<ImportAccountExport>();
        scenario.Services.Replace(ServiceDescriptor.Singleton<IEventLog>(services => services.GetRequiredService<IEventStore>().EventLog));
        var workspace = WorkspaceId.New();
        var character = CharacterId.For(workspace, "fixture-account", "main");
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var notes = Enumerable.Range(0, JournalNoteBook.MaximumNotes - 1)
            .Select(_ => new JournalNoteAdded(new JournalNoteId(Guid.NewGuid()), character, new(new("Existing note"), [], null, null))).ToArray();
        scenario.Given.ForEventSource(workspace).Events([new WorkspaceCreated(new("Fixture"), false), .. notes]);
        var export = new AccountExport(1, "one-batch", "fixture-device", "fixture-account",
            new("forever-atlas-addon", "1", 1), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
            [new("main", "Fixture Main", null, null, null, null, at, new()
            {
                Bags = new(SectionCompleteness.Complete, at, []),
                QuickNotes = [new(new("First note"), at, null), new(new("Second note"), at, null)]
            })]);
        var command = new ImportAccountExport(workspace, export);

        var first = await scenario.Execute(command, TestContext.Current.CancellationToken);
        first.ShouldBeSuccessful();
        Assert.Equal(new ImportAccountExportOutcome(1), first.ResponsePayload);
        await scenario.ShouldHaveAppendedEvent<ImportAccountExport, AccountExportImported>(command.GetEventSourceId());
        await scenario.ShouldHaveAppendedEvent<ImportAccountExport, InventorySectionObserved>(character);
        var recorded = Assert.Single(scenario.AppendedEvents.Select(item => item.Event.Content).OfType<QuickNoteNotedInGame>());

        scenario.Given.ForEventSource(workspace).Events(new JournalNoteDeleted(notes[0].Id));
        var retried = await scenario.Execute(command, TestContext.Current.CancellationToken);
        retried.ShouldBeSuccessful();
        Assert.Equal(new ImportAccountExportOutcome(0), retried.ResponsePayload);
        var accepted = (await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace)).Select(item => item.Content)
            .OfType<QuickNoteNotedInGame>().ToArray();
        Assert.Contains(recorded, accepted);
        Assert.Equal(new[] { "First note", "Second note" }, accepted.Select(note => note.Text.Value).Order());
        Assert.Single(await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, command.GetEventSourceId()));
        Assert.Single((await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, character))
            .Select(item => item.Content).OfType<InventorySectionObserved>());
    }
}
