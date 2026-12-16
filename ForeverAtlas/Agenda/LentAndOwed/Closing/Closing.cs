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

namespace ForeverAtlas.Agenda.LentAndOwed.Closing;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record CloseLentAndOwed(WorkspaceId WorkspaceId, LentAndOwedId EntryId, LoanResolution Resolution) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LentAndOwedClosed, ValidationResult> Handle(WorkspaceContents? workspace, LentAndOwedBook? book, TimeProvider clock)
    {
        if (!LoanRules.Active(workspace, WorkspaceId)) return LoanRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, EntryId, clock.GetUtcNow()) is not { } entry) return LoanRules.MissingEntry();
        if (entry.ClosedAt is not null) return ValidationResult.Error("This entry is already closed.", [nameof(EntryId)]);
        return new LentAndOwedClosed(WorkspaceId, EntryId, Resolution);
    }
}

public class CloseLentAndOwedValidator : CommandValidator<CloseLentAndOwed>
{
    public CloseLentAndOwedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntryId).NotEmpty();
        RuleFor(command => command.Resolution).IsInEnum();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("lent-and-owed-closed")]
public record LentAndOwedClosed(WorkspaceId WorkspaceId, LentAndOwedId EntryId, LoanResolution Resolution);
