using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.AllTheThings;
using ForeverAtlas.Accounts.Import.AllTheThings.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Collections.Observations.AllTheThings;

[ReadModel]
public record AttCollectionObservation(AttAccountId Id, WorkspaceId WorkspaceId, AccountAlias Account, SourceName Source,
    SourceVersion SourceRevision, AttCollectionCategory[] AccountCategories, AttCharacterCollection[] Characters,
    DateTimeOffset ImportedAt)
{
    public static ISubject<IEnumerable<AttCollectionObservation>> AttCollectionsInWorkspace(WorkspaceId workspaceId, IReadModels readModels) =>
        readModels.Observe<AttCollectionObservation>(observation => observation.WorkspaceId == workspaceId);

    public static AttCollectionObservation Reduce(AttCollectionObserved observed, AttCollectionObservation? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Account, observed.Source,
            observed.SourceRevision, observed.AccountCategories, observed.Characters, context.Occurred);

    public static AttCollectionObservation? Reduce(WorkspaceItemRemoved removed, AttCollectionObservation? current) => null;
    public static AttCollectionObservation? Reduce(ImportBatchRemovedWithWorkspace removed, AttCollectionObservation? current) => null;
}
