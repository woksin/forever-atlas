using System.Text;
using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets;
using ForeverAtlas.Progression.Gear.Targets.Backup;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Gear.Targets.Backup.for_GearTargetsSection;

public class when_round_tripping_ranked_targets : an_exported_workspace
{
    [Theory]
    [InlineData(BackupAudience.PrivateExport)]
    [InlineData(BackupAudience.StoredBackup)]
    public async Task should_restore_rank_horizon_note_and_guide_link(BackupAudience audience)
    {
        var source = WorkspaceId.New();
        var character = new CharacterId(OldBankerId);
        GearTarget[] targets = [
            new(character, 1, 100) { Rank = 2, Horizon = GearTargetHorizon.Stopgap },
            new(character, 1, 200) { Rank = 1, Horizon = GearTargetHorizon.Final, SourceNote = new("my sim 12 Jan"), GuideLink = new("https://example.org/guide") },
            new(character, 1, 300)
        ];
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<GearTargetList>(source.Value).Returns(Task.FromResult(new GearTargetList(source, targets)));
        var context = new BackupCaptureContext(source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, audience, false, Options);
        var captured = await new GearTargetsSection(models).Capture(context, TestContext.Current.CancellationToken);
        var export = _export with { FeatureSections = new(_export.FeatureSections, StringComparer.OrdinalIgnoreCase) { [WorkspaceImportSections.GearTargets] = captured!.Value } };
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options));
        var document = WorkspaceImportFile.Read(content, Options, out var readRefusal, BackupOwnerCatalog.Owners());
        if (document is null) throw new InvalidOperationException(readRefusal);
        var plan = WorkspaceImportPlan.Build(document, "Restored", out var refusal) ?? throw new InvalidOperationException(refusal);

        var restored = await GearTargetReplay.From(plan.WorkspaceId,
            [.. plan.Events.Where(entry => entry.EventSourceId.Value == plan.WorkspaceId.Value.ToString()).Select(entry => entry.Event)]);

        restored.Targets.Select(Details).ShouldContainOnly([.. targets.Select(Details)]);
        plan.Sections.ShouldContain(new WorkspaceImportSection(WorkspaceImportSections.GearTargets, 3, 0));
    }

    [Fact]
    public void should_refuse_an_unsafe_guide_link_in_a_backup()
    {
        using var document = JsonDocument.Parse($$"""
            [{"characterId":"{{OldBankerId}}","slot":1,"itemId":100,"guideLink":"javascript:alert(0)"}]
            """);
        var context = new BackupRestoreContext { Workspace = WorkspaceId.New(), Character = id => new CharacterId(id), Json = Options };

        new GearTargetsSection(null!).Restore(document.RootElement, context).Refusal.ShouldNotBeNull();
    }

    static (int ItemId, int? Rank, GearTargetHorizon? Horizon, GearTargetSourceNote? Note, GearTargetGuideLink? Link) Details(GearTarget target) =>
        (target.ItemId, target.Rank, target.Horizon, target.SourceNote, target.GuideLink);
}
