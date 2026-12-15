using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.LentAndOwed.Reopening;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record ReopenLentAndOwed(WorkspaceId WorkspaceId, LentAndOwedId EntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LentAndOwedReopened, ValidationResult> Handle(WorkspaceContents? workspace, LentAndOwedBook? book, TimeProvider clock)
    {
        if (!LoanRules.Active(workspace, WorkspaceId)) return LoanRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, EntryId, clock.GetUtcNow()) is not { } entry) return LoanRules.MissingEntry();
        if (entry.ClosedAt is null) return ValidationResult.Error("This entry is already open.", [nameof(EntryId)]);
        return new LentAndOwedReopened(WorkspaceId, EntryId);
    }
}

public class ReopenLentAndOwedValidator : CommandValidator<ReopenLentAndOwed>
{
    public ReopenLentAndOwedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntryId).NotEmpty();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("lent-and-owed-reopened")]
public record LentAndOwedReopened(WorkspaceId WorkspaceId, LentAndOwedId EntryId);
