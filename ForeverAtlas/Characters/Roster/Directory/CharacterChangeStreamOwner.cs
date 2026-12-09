using System.Reactive.Linq;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Roster.Directory;

/// <summary>The workspace named by a character's authored history, even if the character was never indexed.</summary>
[ReadModel]
public record CharacterChangeStreamOwner([Key] CharacterId Id, WorkspaceId WorkspaceId)
{
    internal static IObservable<IEnumerable<ContributedChange>> ObserveChanges(
        WorkspaceId workspace, IReadModels models, Func<CharacterId[], IObservable<IEnumerable<ContributedChange>>> observe) =>
        ObserveOwnedCharacters(workspace, models)
            .Select(owners => ObserveStreams(workspace, owners, observe))
            .Switch();

    /// <summary>
    /// Tags a character stream's changes, as the list does, with the workspace its own events name, read through a
    /// protected read; a stream whose events name none is left to the workspace's index.
    /// </summary>
    internal static async Task<IEnumerable<ContributedChange>> NameWorkspace(
        RecentChangeUndoContext context, Guid stream, IEnumerable<ContributedChange> changes)
    {
        var owner = await context.ReadProtected<CharacterChangeStreamOwner>(stream, new ReadUndoCharacterStreamOwner(stream));
        return Name(changes, owner);
    }

    internal static IEnumerable<ContributedChange> Name(IEnumerable<ContributedChange> changes, CharacterChangeStreamOwner? owner) =>
        owner is null ? changes : changes.Select(change => change with { Workspace = owner.WorkspaceId });

    static IObservable<(CharacterId Id, bool Named)[]> ObserveOwnedCharacters(WorkspaceId workspace, IReadModels models) =>
        models.Observe<WorkspaceContents>(contents => contents.Id == workspace)
            .Select(rows => rows.FirstOrDefault() is { IsDeleted: false } contents
                ? contents.CharacterIds.Order().Select(id => new CharacterId(id)).ToArray() : null)
            .DistinctUntilChanged(ids => ids is null ? null : string.Join(",", ids.Select(id => id.Value)))
            .Select(indexed => indexed is null
                ? Observable.Return(Array.Empty<(CharacterId Id, bool Named)>())
                : models.Observe<CharacterChangeStreamOwner>(owner => owner.WorkspaceId == workspace || indexed.Contains(owner.Id))
                    .Select(owners => OwnedCharacters(workspace, indexed, owners)))
            .Switch()
            .DistinctUntilChanged(owners => string.Join(",", owners.Select(owner => $"{owner.Id.Value}:{owner.Named}")));

    static (CharacterId Id, bool Named)[] OwnedCharacters(
        WorkspaceId workspace, CharacterId[] indexed, IEnumerable<CharacterChangeStreamOwner> owners)
    {
        var named = owners.ToArray();
        // As in the old journal, an explicit owner takes precedence over the index fallback.
        return [.. named.Where(owner => owner.WorkspaceId == workspace).Select(owner => (owner.Id, Named: true))
            .Concat(indexed.Except(named.Select(owner => owner.Id)).Select(id => (Id: id, Named: false)))
            .OrderBy(owner => owner.Id.Value)];
    }

    static IObservable<IEnumerable<ContributedChange>> ObserveStreams(WorkspaceId workspace, (CharacterId Id, bool Named)[] owners,
        Func<CharacterId[], IObservable<IEnumerable<ContributedChange>>> observe)
    {
        if (owners.Length == 0) return Observable.Return<IEnumerable<ContributedChange>>([]);
        var named = owners.Where(owner => owner.Named).Select(owner => owner.Id.Value).ToHashSet();
        return observe(owners.Select(owner => owner.Id).ToArray()).Select(changes => changes.Select(change =>
            named.Contains(change.StreamId.Value) ? change with { Workspace = workspace } : change));
    }
}

// Protocol-only protected read of the undo plans, like those in UndoDependencies: the workspace a character's history names.
[Command, ProtocolOnly]
internal sealed record ReadUndoCharacterStreamOwner(Guid CharacterSource)
{
    public UndoSnapshot<CharacterChangeStreamOwner> Handle([LookUpBy(nameof(CharacterSource))] CharacterChangeStreamOwner? owner) => UndoReadProtection.Snapshot(owner);
}

/// <summary>Records the workspace named by the same character-stream facts as the legacy journal.</summary>
public class CharacterChangeStreamOwnerProjection : IProjectionFor<CharacterChangeStreamOwner>
{
    public void Define(IProjectionBuilderFor<CharacterChangeStreamOwner> builder) => builder
        .NoAutoMap()
        .From<CharacterArchived>(from => from.SetOnce(owner => owner.WorkspaceId).To(archived => archived.WorkspaceId))
        .From<CharacterRestored>(from => from.SetOnce(owner => owner.WorkspaceId).To(restored => restored.WorkspaceId))
        .From<RosterPlanSet>(from => from.SetOnce(owner => owner.WorkspaceId).To(set => set.WorkspaceId))
        .From<RosterPlanRestored>(from => from.SetOnce(owner => owner.WorkspaceId).To(restored => restored.WorkspaceId))
        .From<TalentBuildSaved>(from => from.SetOnce(owner => owner.WorkspaceId).To(saved => saved.WorkspaceId))
        .From<TalentPlanChangeRestored>(from => from.SetOnce(owner => owner.WorkspaceId).To(restored => restored.WorkspaceId))
        .From<ProfessionSpecializationRecorded>(from => from.SetOnce(owner => owner.WorkspaceId).To(recorded => recorded.WorkspaceId))
        .From<ProfessionSpecializationCleared>(from => from.SetOnce(owner => owner.WorkspaceId).To(cleared => cleared.WorkspaceId))
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<CharacterRemovedWithWorkspace>();
}

/// <summary>Includes character streams with workspace-named history in deletion, independently of the directory or index.</summary>
public sealed class CharacterChangeStreamHistory : IWorkspaceStreamHistory
{
    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models) =>
        (await models.Current<CharacterChangeStreamOwner>(owner => owner.WorkspaceId == workspace))
            .Select(owner => new RemovedStream(owner.Id.Value, new CharacterRemovedWithWorkspace()));
}
