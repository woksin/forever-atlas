using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.EventPrep.Removing;

[Command]
public record RemovePrepWindow(WorkspaceId WorkspaceId, PrepWindowId WindowId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PrepWindowRemoved, ValidationResult> Handle(WorkspaceContents? workspace, PrepWindowBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an active, non-demo workspace.", [nameof(WorkspaceId)]);

        return book?.Find(WindowId) is not null
            ? new PrepWindowRemoved(WindowId)
            : ValidationResult.Error("That prep window is no longer in this workspace.", [nameof(WindowId)]);
    }
}

public class RemovePrepWindowValidator : CommandValidator<RemovePrepWindow>
{
    public RemovePrepWindowValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.WindowId).NotNull().NotEqual(PrepWindowId.NotSet);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("prep-window-removed")]
public record PrepWindowRemoved(PrepWindowId WindowId);
