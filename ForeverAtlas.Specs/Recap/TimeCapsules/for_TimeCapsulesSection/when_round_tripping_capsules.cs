using System.Text;
using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Recap.TimeCapsules;
using ForeverAtlas.Recap.TimeCapsules.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_TimeCapsulesSection;

public class when_round_tripping_capsules
{
    [Theory]
    [InlineData(BackupAudience.StoredBackup, false)]
    [InlineData(BackupAudience.PrivateExport, true)]
    public async Task should_restore_past_dates_and_preserve_targets_and_notes(BackupAudience audience, bool includeCharacter)
    {
        var workspace = new CapsuleWorkspace();
        var date = new TimeCapsule(new(Guid.NewGuid()), new("Date fixture"), new(2026, 5, 12), null, "Unknown/FutureZone");
        var level = new TimeCapsule(new(Guid.NewGuid()), new("Level fixture"), null, new(workspace.CharacterId, "Willowmere", 60));
        var section = Section(workspace, date, level);
        var captured = await section.Capture(new(workspace.Id, [new(workspace.CharacterId.Value, false)], new HashSet<Guid> { workspace.CharacterId.Value },
            audience, false, BackupJson.Options), TestContext.Current.CancellationToken);
        var backup = new WorkspaceExport(2, false, []);
        backup.FeatureSections.Add(section.Name, captured!.Value);
        var text = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(backup, BackupJson.Options));
        var document = WorkspaceImportFile.Read(text, BackupJson.Options, out var refusal, BackupOwnerCatalog.With([section]));
        Assert.Null(refusal);
        var imported = includeCharacter ? CharacterId.New() : null;
        var destination = WorkspaceId.New();

        var plan = section.Restore(document!.Export.FeatureSections[section.Name], BackupJson.RestoreContext(destination, id => id == workspace.CharacterId.Value ? imported : null));

        Assert.Null(plan.Refusal);
        Assert.Equal(new[] { date, level with { LevelTarget = level.LevelTarget! with { CharacterId = imported } } },
            plan.Events.Select(e => Assert.IsType<TimeCapsuleSealed>(e.Event).Capsule));
    }

    [Fact]
    public void should_count_an_unchanged_level_capsule_as_identical_after_its_character_was_remapped()
    {
        var workspace = new CapsuleWorkspace();
        var capsule = LevelCapsule(workspace);
        var restoredId = CharacterId.New();
        var section = Section(workspace);
        var incoming = Assert.Single(section.Preview(JsonSerializer.SerializeToElement(new[] { capsule }, BackupJson.Options), BackupJson.PreviewSide));
        var restored = capsule with { LevelTarget = capsule.LevelTarget! with { CharacterId = restoredId } };
        var live = Assert.Single(section.Preview(JsonSerializer.SerializeToElement(new[] { restored }, BackupJson.Options), BackupJson.PreviewSide));
        var rows = new BackupMatchRows([new(incoming, live, BackupMatchState.Conflicting)], [live],
            source => new(false, source == workspace.CharacterId.Value ? restoredId.Value : null, false), WorkspaceId.New(), "fixture") { Json = BackupJson.Options };

        section.Matched(section.Name, rows);

        Assert.Equal(BackupMatchState.Identical, Assert.Single(rows.Rows).State);
    }

    [Fact]
    public void should_skip_a_level_capsule_when_merging_without_its_character()
    {
        var workspace = new CapsuleWorkspace();
        var destination = WorkspaceId.New();
        var capsule = LevelCapsule(workspace);
        var section = Section(workspace);
        var plan = section.Restore(JsonSerializer.SerializeToElement(new[] { capsule }, BackupJson.Options),
            new() { Workspace = destination, Character = _ => null, IsMerge = true, Json = BackupJson.Options });

        Assert.Null(plan.Refusal);
        Assert.Empty(plan.Events);
        Assert.Equal(1, plan.Skipped);
        Assert.Equal(WorkspaceImportWarnings.TimeCapsuleCharacterNotFound, plan.MissingReferenceCode);
    }

    static TimeCapsule LevelCapsule(CapsuleWorkspace workspace) =>
        new(new(Guid.NewGuid()), new("Level fixture"), null, new(workspace.CharacterId, "Willowmere", 60));

    [Fact]
    public async Task should_leave_notes_out_of_the_advisory_snapshot()
    {
        var workspace = new CapsuleWorkspace();
        var section = Section(workspace, new TimeCapsule(new(Guid.NewGuid()), new("Private fixture"), CapsuleWorkspace.Today, null));

        var result = await section.Capture(new(workspace.Id, [], new HashSet<Guid>(), BackupAudience.MergeSnapshot, false, BackupJson.Options),
            TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    static TimeCapsulesSection Section(CapsuleWorkspace workspace, params TimeCapsule[] capsules)
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<TimeCapsuleBook>(workspace.Id.Value).Returns(Task.FromResult(new TimeCapsuleBook(workspace.Id, capsules)));
        return new(models);
    }
}
