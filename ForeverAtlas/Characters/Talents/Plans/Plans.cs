using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.RenamingBuild;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Talents.Plans;

[ReadModel]
public record CharacterTalentPlans(CharacterId Id, WorkspaceId WorkspaceId, TalentBuild[] Builds, TalentBuildId? TargetBuildId)
{
    public const int MaximumBuilds = 12;

    [NotAnExport("Reads the player's talent plans for a character in the selected workspace.")]
    public static ISubject<IEnumerable<CharacterTalentPlans>> TalentPlansForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.Id == characterId && row.RetiredAt == null)
            .CombineLatest(models.Observe<CharacterTalentPlans>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
                (characters, plans) => characters.Any() ? plans : []).AsLiveQuery();

    public static CharacterTalentPlans Reduce(TalentBuildSaved saved, CharacterTalentPlans? current, EventContext context) =>
        (current ?? Empty(saved.WorkspaceId, context)).WithBuild(saved.Build.Id, saved.Build);

    public static CharacterTalentPlans? Reduce(TalentBuildRenamed renamed, CharacterTalentPlans? current) =>
        current?.Find(renamed.BuildId) is { } before ? current.WithBuild(renamed.BuildId, before with { Name = renamed.Name }) : current;

    public static CharacterTalentPlans? Reduce(TalentBuildDeleted deleted, CharacterTalentPlans? current) =>
        current is null ? null : current.WithBuild(deleted.BuildId, null) with
        { TargetBuildId = current.TargetBuildId == deleted.BuildId ? null : current.TargetBuildId };

    public static CharacterTalentPlans? Reduce(TalentBuildTargetSet set, CharacterTalentPlans? current) =>
        current is not null && (set.BuildId is null || current.Find(set.BuildId) is not null) ? current with { TargetBuildId = set.BuildId } : current;

    public static CharacterTalentPlans Reduce(TalentPlanChangeRestored restored, CharacterTalentPlans? current, EventContext context)
    {
        var plans = current ?? Empty(restored.WorkspaceId, context);
        return (restored.BuildId is { } id ? plans.WithBuild(id, restored.Build) : plans) with { TargetBuildId = restored.TargetBuildId };
    }

    public static CharacterTalentPlans? Reduce(WorkspaceItemRemoved removed, CharacterTalentPlans? current) => null;
    public static CharacterTalentPlans? Reduce(CharacterRemovedWithWorkspace removed, CharacterTalentPlans? current) => null;

    internal TalentBuild? Find(TalentBuildId? id) => Builds.FirstOrDefault(build => build.Id == id);

    CharacterTalentPlans WithBuild(TalentBuildId id, TalentBuild? build) => this with
    {
        Builds = [.. Builds.Where(row => row.Id != id).Concat(build is null ? [] : new[] { build }).OrderBy(row => row.Id.Value)]
    };

    static CharacterTalentPlans Empty(WorkspaceId workspaceId, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), workspaceId, [], null);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("talent-plan-change-restored")]
public record TalentPlanChangeRestored(WorkspaceId WorkspaceId, TalentBuildId? BuildId, TalentBuild? Build, TalentBuildId? TargetBuildId);
