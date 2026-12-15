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

namespace ForeverAtlas.Agenda.LentAndOwed.Revising;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record ReviseLentAndOwed(WorkspaceId WorkspaceId, LentAndOwedId EntryId, [property: NotAudited] LentAndOwedTerms Terms) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LentAndOwedRevised, ValidationResult> Handle(WorkspaceContents? workspace, LentAndOwedBook? book, TimeProvider clock)
    {
        if (!LoanRules.Active(workspace, WorkspaceId)) return LoanRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, EntryId, clock.GetUtcNow()) is null) return LoanRules.MissingEntry();
        return new LentAndOwedRevised(WorkspaceId, EntryId, Terms.Normalized());
    }
}

public class ReviseLentAndOwedValidator : CommandValidator<ReviseLentAndOwed>
{
    public ReviseLentAndOwedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.EntryId).NotEmpty();
        RuleFor(command => command.Terms).RequireTerms();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("lent-and-owed-revised")]
public record LentAndOwedRevised(WorkspaceId WorkspaceId, LentAndOwedId EntryId, LentAndOwedTerms Terms);
