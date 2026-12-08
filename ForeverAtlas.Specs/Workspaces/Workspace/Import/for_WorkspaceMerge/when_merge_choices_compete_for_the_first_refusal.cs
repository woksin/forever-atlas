using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Backup;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Backup;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_merge_choices_compete_for_the_first_refusal
{
    [Theory]
    [InlineData(false, WorkspaceImportSections.RosterPlans)]
    [InlineData(true, "levelingTargets")]
    public void should_report_the_first_invalid_choice_in_merge_order(bool skipRoster, string expectedSection)
    {
        var workspace = WorkspaceId.New();
        var character = Guid.NewGuid();
        var models = Substitute.For<IReadModels>();
        var section = new LevelingTargetsSection(models);
        var incoming = new WorkspaceExport(2, false, []);
        incoming.FeatureSections.Add(WorkspaceImportSections.RosterPlans, JsonSerializer.SerializeToElement(
            new[] { new { characterId = character, plan = new { professions = new[] { "Tailoring" }, secondarySkills = Array.Empty<string>(), roles = Array.Empty<int>() } } }));
        incoming.FeatureSections.Add(WorkspaceImportSections.AccountGoals, JsonSerializer.SerializeToElement(
            new[] { new AccountGoalExport(Guid.NewGuid(), "Fixture goal", GoalTarget.Manual, [], null, null, [], DateTimeOffset.UnixEpoch, null) },
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        incoming.FeatureSections.Add(section.Name,
            JsonSerializer.SerializeToElement(new[] { new { characterId = character, level = 40, date = new DateOnly(2031, 5, 31) } }));
        var document = new WorkspaceImportDocument(incoming, [], "fixture-fingerprint") { Translators = [new RosterPlansSection(models), section, new AccountGoalsSection(models)] };
        var merge = new WorkspaceMerge(workspace, document, new(2, false, []), new WorkspaceContents(workspace, false, [], []), null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>());
        var choices = new Dictionary<string, WorkspaceMergeChoice>
        {
            [WorkspaceImportSections.AccountGoals] = WorkspaceMergeChoice.TakeIncoming,
            [section.Name] = WorkspaceMergeChoice.TakeIncoming,
            [WorkspaceImportSections.RosterPlans] = skipRoster ? WorkspaceMergeChoice.Skip : WorkspaceMergeChoice.TakeIncoming
        };

        var plan = merge.Plan(choices, null, out var refusal);

        plan.ShouldBeNull();
        refusal.ShouldContain($"\"{expectedSection}\"", StringComparison.Ordinal);
    }
}
