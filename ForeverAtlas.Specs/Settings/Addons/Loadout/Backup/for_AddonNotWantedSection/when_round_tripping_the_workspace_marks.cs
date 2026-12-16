using System.Text;
using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Settings.Addons.Loadout;
using ForeverAtlas.Settings.Addons.Loadout.Backup;
using ForeverAtlas.Settings.Addons.Loadout.Marking;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Settings.Addons.Loadout.Backup.for_AddonNotWantedSection;

public class when_round_tripping_the_workspace_marks : an_exported_workspace
{
    const string AddonNotWanted = "addonNotWanted";

    [Theory]
    [InlineData(BackupAudience.PrivateExport)]
    [InlineData(BackupAudience.StoredBackup)]
    public async Task should_restore_only_current_marks_on_the_new_workspace(BackupAudience audience)
    {
        var source = WorkspaceId.New();
        var report = new AddonLoadoutReport([new("Auctionator", "1.2.3", ObservedAt)], [new(OldBankerId, ObservedAt, 0, [])]);
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<AddonLoadout>(source.Value)
            .Returns(Task.FromResult<AddonLoadout?>(new(source, report, ["Questie", "Details"])));
        var section = new AddonNotWantedSection(models);

        var capture = new BackupCaptureContext(source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, audience, false, Options);
        var captured = await section.Capture(capture, TestContext.Current.CancellationToken);
        var document = Read(captured ?? throw new InvalidOperationException("Expected marked add-ons in the backup."), out var readRefusal);
        readRefusal.ShouldBeNull();
        document!.UnknownSections.ShouldBeEmpty();

        var plan = WorkspaceImportPlan.Build(document, "Restored", out var refusal);

        refusal.ShouldBeNull();
        plan!.WorkspaceId.ShouldNotEqual(source);
        var destination = plan.WorkspaceId.Value.ToString();
        plan.Events.Where(entry => entry.Event is AddonNotWantedSet).Select(entry => (entry.EventSourceId.Value, (AddonNotWantedSet)entry.Event))
            .ShouldContainOnly((destination, new AddonNotWantedSet("Details", true)), (destination, new AddonNotWantedSet("Questie", true)));
        plan.Events.ShouldNotContain(entry => entry.Event is AddonLoadoutReported);
        plan.Sections.ShouldContain(new WorkspaceImportSection(AddonNotWanted, 2, 0));
    }

    [Theory]
    [InlineData("[\"Questie\",\"questie\"]")]
    [InlineData("[\"Questie\",\"../outside\"]")]
    [InlineData("[\"Questie\",null]")]
    [InlineData("{\"addon\":\"Questie\"}")]
    public void should_refuse_invalid_or_duplicate_marks(string entries)
    {
        using var document = JsonDocument.Parse(entries);
        Refuse(document.RootElement);
    }

    [Fact]
    public void should_refuse_a_backup_with_more_marks_than_the_workspace_accepts() =>
        Refuse(JsonSerializer.SerializeToElement(Enumerable.Range(0, AddonLoadoutReport.MaximumRows + 1).Select(index => $"Addon{index}")));

    void Refuse(JsonElement entries)
    {
        Read(entries, out var refusal).ShouldBeNull();
        refusal.ShouldNotBeNull();
    }

    WorkspaceImportDocument? Read(JsonElement entries, out string? refusal)
    {
        var export = _export with { FeatureSections = new(_export.FeatureSections, StringComparer.OrdinalIgnoreCase) { [AddonNotWanted] = entries } };
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options));
        return WorkspaceImportFile.Read(content, Options, out refusal, BackupOwnerCatalog.Owners());
    }
}
