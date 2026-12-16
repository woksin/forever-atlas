using System.Text;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Backup;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_reimporting_quick_notes_after_a_full_restore
{
    [Fact]
    public async Task should_keep_the_restored_note_without_reviving_the_deleted_note()
    {
        await using var scenario = new CommandScenario<ImportAccountExport>();
        IEventLog log = null!;
        scenario.Services.Replace(ServiceDescriptor.Singleton<IEventLog>(services => log = services.GetRequiredService<IEventStore>().EventLog));
        var workspace = WorkspaceId.New();
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var token = TestContext.Current.CancellationToken;
        var snapshot = new AccountExport(1, "first-batch", "fixture-device", "fixture-account",
            new("forever-atlas-addon", "1", 1), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
            [new("main", "Fixture Main", null, null, null, null, at, new()
            {
                QuickNotes = [new(new("Keep this note"), at, null), new(new("Delete this note"), at, null)]
            })]);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));
        (await scenario.Execute(new(workspace, snapshot), token)).ShouldBeSuccessful();
        var imported = scenario.AppendedEvents.Select(item => item.Event.Content).OfType<QuickNoteNotedInGame>().ToArray();
        var deleted = imported.Single(note => note.Text.Value == "Delete this note");
        scenario.Given.ForEventSource(workspace).Events(new JournalNoteDeleted(deleted.Id));
        (await scenario.Execute(new(workspace, snapshot), token)).ShouldBeSuccessful();

        var character = deleted.CharacterId.Value;
        var models = Substitute.For<IReadModels>();
        var kept = imported.Single(note => note.Id != deleted.Id);
        var book = JournalNoteBook.Reduce(kept, null, Cratis.Chronicle.Events.EventContext.EmptyWithEventSourceId(workspace) with { Occurred = at });
        models.GetInstanceById<JournalNoteBook>(workspace.Value).Returns(Task.FromResult<JournalNoteBook?>(book));
        IWorkspaceBackupSection[] sections = [new JournalNotesSection(models, log, Defaults.Instance.EventTypes), new QuickNoteReceiptsSection(log, Defaults.Instance.EventTypes)];
        var capture = new BackupCaptureContext(workspace, [new(character, false)], new HashSet<Guid> { character }, BackupAudience.PrivateExport, false, BackupJson.Options);
        var file = new WorkspaceExport(2, false,
            [snapshot with { Characters = [snapshot.Characters.Single() with { Sections = new() }] }],
            CharacterIdentities: [new(character, snapshot.AccountAlias, snapshot.Characters.Single().SourceCharacterKey)]);
        foreach (var section in sections)
            file.FeatureSections.Add(section.Name, (await section.Capture(capture, token))!.Value);
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(file, BackupJson.Options));
        var read = WorkspaceImportFile.Read(content, BackupJson.Options, out var refusal, BackupOwnerCatalog.With(sections));
        Assert.True(read is not null, refusal);
        var plan = WorkspaceImportPlan.Build(read, "Restored", out refusal);
        Assert.True(plan is not null, refusal);
        Assert.NotEqual(workspace, plan.WorkspaceId);
        var restored = Assert.Single(plan.Events.Select(item => item.Event).OfType<JournalNoteRestored>());
        Assert.Equal((kept.Text, kept.SourceKey), (restored.Note.Details.Text, restored.Note.InGame!.SourceKey));
        foreach (var stream in plan.Events.GroupBy(item => item.EventSourceId))
            scenario.Given.ForEventSource(stream.Key).Events([.. stream.Select(item => item.Event)]);

        // A different batch means the workspace import's existing-batch check cannot hide a duplicate.
        (await scenario.Execute(new(plan.WorkspaceId, snapshot with { BatchId = "second-batch" }), token)).ShouldBeSuccessful();
        var history = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, plan.WorkspaceId);
        Assert.Empty(history.Select(item => item.Content).OfType<QuickNoteNotedInGame>());
    }
}
