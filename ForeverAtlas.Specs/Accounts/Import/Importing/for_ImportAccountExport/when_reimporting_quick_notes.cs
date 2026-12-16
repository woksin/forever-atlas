using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.for_ImportAccountExport;

public class when_reimporting_quick_notes
{
    static readonly DateTimeOffset NoteTime = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task should_import_only_new_notes_even_after_deletion()
    {
        await using var scenario = new CommandScenario<ImportAccountExport>();
        scenario.Services.Replace(ServiceDescriptor.Singleton<IEventLog>(services => services.GetRequiredService<IEventStore>().EventLog));
        var workspace = WorkspaceId.New();
        var original = new ExportedQuickNote(new("Check mailbox"), NoteTime, new("Ironforge"));
        var another = original with { Text = new("Restock food") };
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));

        var first = await scenario.Execute(new(workspace, Export("first", original, original)), TestContext.Current.CancellationToken);
        first.ShouldBeSuccessful();
        var imported = Assert.Single(scenario.AppendedEvents.Select(recorded => recorded.Event.Content).OfType<QuickNoteNotedInGame>());
        Assert.Equal(CharacterId.For(workspace, "fixture-account", "main"), imported.CharacterId);
        Assert.Equal((original.Text, original.Zone, NoteTime), (imported.Text, imported.Zone, imported.NotedAt));
        scenario.Given.ForEventSource(workspace).Events(new JournalNoteDeleted(imported.Id));

        var second = await scenario.Execute(new(workspace, Export("second", original, another)), TestContext.Current.CancellationToken);
        second.ShouldBeSuccessful();
        var notes = (await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace))
            .Select(recorded => recorded.Content).OfType<QuickNoteNotedInGame>();
        Assert.Equal([original.Text, another.Text], notes.Select(note => note.Text));
    }

    [Fact]
    public async Task should_import_json_and_addon_text_variants_as_one_note()
    {
        await using var scenario = new CommandScenario<ImportAccountExport>();
        scenario.Services.Replace(ServiceDescriptor.Singleton<IEventLog>(services => services.GetRequiredService<IEventStore>().EventLog));
        var workspace = WorkspaceId.New();
        var normalized = new ExportedQuickNote(new("Check mailbox"), NoteTime, null);
        var padded = normalized with { Text = new("  Check\t mailbox  ") };
        var cancellation = TestContext.Current.CancellationToken;
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));
        (await scenario.Execute(new(workspace, Export("addon", normalized)), cancellation)).ShouldBeSuccessful();

        (await scenario.Execute(new(workspace, Export("json", padded)), cancellation)).ShouldBeSuccessful();

        var notes = (await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace))
            .Select(recorded => recorded.Content).OfType<QuickNoteNotedInGame>();
        notes.Single().Text.ShouldEqual(normalized.Text);
    }

    static AccountExport Export(string batch, params ExportedQuickNote[] notes) => new(1, batch, "fixture-device", "fixture-account",
        new("forever-atlas-addon", "1", 1), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), NoteTime,
        [new("main", "Fixture Main", null, null, null, null, NoteTime, new() { QuickNotes = notes })]);
}
