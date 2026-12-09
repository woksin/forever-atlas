using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.PlayWindows.Setting;

/// <summary>States the whole weekly availability at once. An empty list clears it.</summary>
[Command]
public record SetPlayWindows(WorkspaceId WorkspaceId, IEnumerable<PlayWindow> Windows) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<ActiveWorkspace, ValidationResult> Provide(WorkspaceContents? workspace) => workspace is { IsDeleted: false }
        ? new ActiveWorkspace(workspace.Id)
        : ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

    public PlayWindowsSet Handle(ActiveWorkspace workspace) => new(PlayWindowRules.Ordered(Windows));

    public sealed record ActiveWorkspace(WorkspaceId Id);
}

public class SetPlayWindowsValidator : CommandValidator<SetPlayWindows>
{
    public SetPlayWindowsValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Windows)
            .Must(windows => PlayWindowRules.Problem(windows?.ToArray()) is null)
            .WithMessage(command => PlayWindowRules.Problem(command.Windows?.ToArray()) ?? string.Empty);
    }
}

/// <summary>The player stated when they can usually play, replacing any earlier statement. Empty means none stated.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("play-windows-set")]
public record PlayWindowsSet(PlayWindow[] Windows);

/// <summary>The player's stated weekly availability for one workspace. Absent while none is stated.</summary>
[ReadModel]
public record PlayWindowAvailability(WorkspaceId Id, PlayWindow[] Windows, DateTimeOffset SetAt)
{
    public static ISubject<IEnumerable<PlayWindowAvailability>> PlayWindowsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<PlayWindowAvailability>(availability => availability.Id == workspaceId);

    public static PlayWindowAvailability? Reduce(PlayWindowsSet set, PlayWindowAvailability? current, EventContext context) =>
        set.Windows is { Length: > 0 } windows ? new(new(Guid.Parse(context.EventSourceId.Value)), windows, context.Occurred) : null;

    public static PlayWindowAvailability? Reduce(WorkspaceDeleted deleted, PlayWindowAvailability? current) => null;
}
