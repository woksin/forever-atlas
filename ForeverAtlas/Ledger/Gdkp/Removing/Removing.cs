using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Gdkp.Removing;

[Command]
public record RemoveGdkpCash(LedgerEntryId EntryId, WorkspaceId WorkspaceId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => EntryId is null ? EventSourceId.Unspecified : EntryId;

    public Result<LedgerEntryVoided, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, LedgerEntry? entry) =>
        workspace is { IsDeleted: false } && GdkpCash.IsActiveEntry(entry, WorkspaceId)
            ? new LedgerEntryVoided()
            : ValidationResult.Error("Only an active GDKP entry of this workspace can be removed.", [nameof(EntryId)]);
}

public class RemoveGdkpCashValidator : CommandValidator<RemoveGdkpCash>
{
    public RemoveGdkpCashValidator()
    {
        RuleFor<LedgerEntryId>(command => command.EntryId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
    }
}

/// <summary>Returns a voided GDKP entry to the ledger without changing its authored fields.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("gdkp-cash-unvoided")]
public record GdkpCashUnvoided;
