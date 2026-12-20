using System.Text;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Abandoning;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Today.Challenges.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Today.Challenges.for_ChallengesSection;

public class when_round_tripping_accepted_challenges : an_exported_workspace
{
    [Theory]
    [InlineData(BackupAudience.PrivateExport)]
    [InlineData(BackupAudience.StoredBackup)]
    public async Task should_restore_only_accepted_challenges_and_remap_the_character(BackupAudience audience)
    {
        var source = WorkspaceId.New();
        var levels = new WeeklyChallengeAccepted(source, new(Guid.NewGuid()), new("2025-12-01"), new(ChallengeKind.Levels), 2, new(OldBankerId), null);
        var farm = new WeeklyChallengeAccepted(source, new(Guid.NewGuid()), new("2025-11-24"), new(ChallengeKind.FarmRate), 500, null, "Felwood");
        var goals = new WeeklyChallengeAccepted(source, new(Guid.NewGuid()), new("2025-12-01"), new(ChallengeKind.Goals), 1, null, null);
        using var events = new EventScenario();
        await events.Given.ForEventSource(source).Events(new WorkspaceCreated(new("Local"), false),
            levels, farm, goals, new WeeklyChallengeAbandoned(source, goals.ChallengeId, ObservedAt));
        var section = new ChallengesSection(events.ReadModels);
        var capture = new BackupCaptureContext(source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, audience, false, Options);
        var backup = await section.Capture(capture, TestContext.Current.CancellationToken);
        var export = _export with { FeatureSections = new(_export.FeatureSections, StringComparer.OrdinalIgnoreCase) { [section.Name] = backup!.Value } };

        Plan(Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options)));

        _refusal.ShouldBeNull();
        var restored = RecordedFor<WeeklyChallengeAccepted>();
        restored.All(entry => entry.EventSourceId == (EventSourceId)_plan!.WorkspaceId).ShouldBeTrue();
        restored.Select(entry => (WeeklyChallengeAccepted)entry.Event).ShouldEqual([
            levels with { WorkspaceId = _plan!.WorkspaceId, CharacterId = NewBankerId },
            farm with { WorkspaceId = _plan.WorkspaceId },
        ]);
        Section(section.Name).Restored.ShouldEqual(2);
    }
}
