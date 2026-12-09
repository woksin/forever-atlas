using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.EventPrep.Editing;

[Command]
public record EditPrepWindow(WorkspaceId WorkspaceId, PrepWindowId WindowId, [property: NotAudited] PrepWindowDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PrepWindowEdited, ValidationResult> Handle(WorkspaceContents? workspace, PrepWindowBook? book, WantedList? wanted)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (book?.Find(WindowId) is not { } previous)
            return ValidationResult.Error("That prep window is no longer in this workspace.", [nameof(WindowId)]);
        if (!Details.UsesOnlyWantedItems(wanted, previous.Details))
            return ValidationResult.Error("Enter a valid prep window and select items from the wanted list.", [nameof(Details)]);

        var calendar = Details.MatchCalendar(workspace, previous.Details.Calendar);
        return Details.Calendar is not null && calendar is null
            ? ValidationResult.Error("Choose a calendar sighting from this workspace or enter the dates yourself.", [nameof(Details)])
            : new PrepWindowEdited(WindowId, Details.Normalized(calendar));
    }
}

public class EditPrepWindowValidator : CommandValidator<EditPrepWindow>
{
    public EditPrepWindowValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.WindowId).NotNull().NotEqual(PrepWindowId.NotSet);
        RuleFor(command => command.Details).Must(details => details is not null && details.IsValid())
            .WithMessage("Enter a valid prep window and select items from the wanted list.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("prep-window-edited")]
public record PrepWindowEdited(PrepWindowId WindowId, PrepWindowDetails Details);
