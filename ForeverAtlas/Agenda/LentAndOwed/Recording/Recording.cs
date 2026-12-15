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

namespace ForeverAtlas.Agenda.LentAndOwed.Recording;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record RecordLentAndOwed(WorkspaceId WorkspaceId, [property: NotAudited] LentAndOwedTerms Terms) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<LentAndOwedRecorded, ValidationResult> Handle(WorkspaceContents? workspace, LentAndOwedBook? book, TimeProvider clock)
    {
        if (!LoanRules.Active(workspace, WorkspaceId)) return LoanRules.InactiveWorkspace();
        if (book?.RetainedAt(clock.GetUtcNow()).Take(LentAndOwedBook.MaximumEntries).Count() == LentAndOwedBook.MaximumEntries)
            return ValidationResult.Error("This workspace has reached its lent and owed log limit.", [nameof(WorkspaceId)]);
        return new LentAndOwedRecorded(WorkspaceId, new(Guid.NewGuid()), Terms.Normalized());
    }
}

public class RecordLentAndOwedValidator : CommandValidator<RecordLentAndOwed>
{
    public RecordLentAndOwedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Terms).RequireTerms();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("lent-and-owed-recorded")]
public record LentAndOwedRecorded(WorkspaceId WorkspaceId, LentAndOwedId EntryId, LentAndOwedTerms Terms);
