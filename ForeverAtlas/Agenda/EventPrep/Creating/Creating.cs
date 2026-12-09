using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.EventPrep.Creating;

[Command]
public record CreatePrepWindow(WorkspaceId WorkspaceId, PrepWindowId WindowId, [property: NotAudited] PrepWindowDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PrepWindowCreated, ValidationResult> Handle(WorkspaceContents? workspace, PrepWindowBook? book, WantedList? wanted)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);
        if (book?.Find(WindowId) is not null)
            return ValidationResult.Error("This prep window already exists.", [nameof(WindowId)]);
        if (book?.Windows.Length >= PrepWindowBook.MaximumWindows)
            return ValidationResult.Error("Remove a saved prep window before adding another.", [nameof(WindowId)]);
        if (!Details.UsesOnlyWantedItems(wanted))
            return ValidationResult.Error("Enter a valid prep window and select items from the wanted list.", [nameof(Details)]);

        var calendar = Details.MatchCalendar(workspace);
        return Details.Calendar is not null && calendar is null
            ? ValidationResult.Error("Choose a calendar sighting from this workspace or enter the dates yourself.", [nameof(Details)])
            : new PrepWindowCreated(WindowId, Details.Normalized(calendar));
    }
}

public class CreatePrepWindowValidator : CommandValidator<CreatePrepWindow>
{
    public CreatePrepWindowValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.WindowId).NotNull().NotEqual(PrepWindowId.NotSet);
        RuleFor(command => command.Details).Must(details => details is not null && details.IsValid())
            .WithMessage("Enter a valid prep window and select items from the wanted list.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("prep-window-created")]
public record PrepWindowCreated(PrepWindowId WindowId, PrepWindowDetails Details);
