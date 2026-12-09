using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.AllTheThings.Importing;

[Command]
public record ImportAllTheThings(WorkspaceId WorkspaceId, AccountAlias Account, [property: NotAudited] string Content) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() =>
        WorkspaceId is not null && AllTheThingsFile.ValidAlias(Account?.Value) && AllTheThingsFile.CanHash(Content)
            ? AllTheThingsFile.BatchId(WorkspaceId, Account!.Value, Content)
            : EventSourceId.Unspecified;

    public Result<AttImportPlan, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var parsed = AllTheThingsFile.Parse(Content);
        if (!parsed.TryGetResult(out var file)) return parsed.GetError();

        var accountId = AttAccountId.For(WorkspaceId, Account.Value);
        return new AttImportPlan(AllTheThingsFile.BatchId(WorkspaceId, Account.Value, Content), accountId,
            workspace.BatchIds.Contains(accountId.Value), file);
    }

    public IEnumerable<EventForEventSourceId> Handle(AttFileReceipt? receipt, AttImportPlan plan)
    {
        if (receipt is not null) yield break;

        yield return new(plan.BatchId, new AttFileAccepted(WorkspaceId));
        yield return new(WorkspaceId, new PinnedAdapterImportAccepted("allthethings"));
        yield return new(plan.AccountId, new AttCollectionObserved(WorkspaceId, new(Account.Value.Trim()), AllTheThingsFile.Source,
            new(AllTheThingsFile.Revision), plan.File.Account, plan.File.Characters));
        yield return new(WorkspaceId, new WorkspaceImportIndexed(plan.BatchId, []));
        if (!plan.AccountIndexed)
        {
            yield return new(WorkspaceId, new WorkspaceImportIndexed(new ImportBatchId(plan.AccountId.Value), []));
        }
    }

    public sealed record AttImportPlan(ImportBatchId BatchId, AttAccountId AccountId, bool AccountIndexed, AttCollections File);
}

public class ImportAllTheThingsValidator : CommandValidator<ImportAllTheThings>
{
    public ImportAllTheThingsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Account == null ? null : command.Account.Value)
            .Must(AllTheThingsFile.ValidAlias)
            .WithMessage("Enter an account alias of 1 to 80 characters without control characters.")
            .OverridePropertyName(nameof(ImportAllTheThings.Account));
        RuleFor(command => command.Content).NotEmpty().MaximumLength(AllTheThingsFile.MaxBytes);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("att-file-accepted")]
public record AttFileAccepted(WorkspaceId WorkspaceId);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("att-collection-observed")]
public record AttCollectionObserved(WorkspaceId WorkspaceId, AccountAlias Account, SourceName Source,
    SourceVersion SourceRevision, AttCollectionCategory[] AccountCategories, AttCharacterCollection[] Characters);

[ReadModel]
[FromEvent<AttFileAccepted>]
[RemovedWith<WorkspaceItemRemoved>]
[RemovedWith<ImportBatchRemovedWithWorkspace>]
public record AttFileReceipt(ImportBatchId Id, WorkspaceId WorkspaceId);
