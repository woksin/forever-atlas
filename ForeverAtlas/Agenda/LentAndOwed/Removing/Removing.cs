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

namespace ForeverAtlas.Agenda.LentAndOwed.Removing;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record RemoveLentAndOwed(WorkspaceId WorkspaceId, LentAndOwedId EntryId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LentAndOwedRemoved, ValidationResult> Handle(WorkspaceContents? workspace, LentAndOwedBook? book, TimeProvider clock)
    {
        if (!LoanRules.Active(workspace, WorkspaceId)) return LoanRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, EntryId, clock.GetUtcNow()) is null) return LoanRules.MissingEntry();
        return new LentAndOwedRemoved(WorkspaceId, EntryId);
    }
}

public class RemoveLentAndOwedValidator : CommandValidator<RemoveLentAndOwed>
{
    public RemoveLentAndOwedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntryId).NotEmpty();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("lent-and-owed-removed")]
public record LentAndOwedRemoved(WorkspaceId WorkspaceId, LentAndOwedId EntryId);
