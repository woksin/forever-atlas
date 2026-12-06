using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.Projections.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.Targets;

/// <summary>Character history used for protected decisions, never a cross-source lookup.</summary>
[ReadModel, Passive, FromEvent<LevelingTargetSet>, RemovedWith<LevelingTargetCleared>, RemovedWith<CharacterArchived>, RemovedWith<CharacterIdentityAbsorbed>]
public record CurrentTarget(CharacterId Id, TargetLevel Level, TargetDate Date);

[ReadModel]
public record LevelingTargetBook(WorkspaceId Id, IEnumerable<LevelingTarget> Entries)
{
    [NotAnExport("Player-authored targets in the selected workspace.")]
    public static ISubject<IEnumerable<LevelingTargetBook>> LevelingTargetsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<LevelingTargetBook>(book => book.Id == workspaceId);
}

public class TargetsProjection : IProjectionFor<LevelingTargetBook>
{
    public void Define(IProjectionBuilderFor<LevelingTargetBook> builder) => builder
        .Children(book => book.Entries, targets => targets
            .IdentifiedBy(target => target.CharacterId)
            .From<LevelingTargetSet>(set => set.UsingParentKey(e => e.WorkspaceId)
                .Set(target => target.CharacterId).ToEventSourceId()
                .Set(target => target.Level).To(e => e.Level)
                .Set(target => target.Date).To(e => e.Date))
            .RemovedWith<LevelingTargetCleared>(clear => clear.UsingParentKey(e => e.WorkspaceId))
            .RemovedWith<CharacterArchived>(archive => archive.UsingParentKey(e => e.WorkspaceId))
            .RemovedWith<CharacterIdentityAbsorbed>(link => link.UsingParentKey(e => e.WorkspaceId)))
        .RemovedWith<WorkspaceDeleted>();
}
