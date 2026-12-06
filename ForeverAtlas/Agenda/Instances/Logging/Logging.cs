using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Instances.Logging;

/// <summary>
/// Records by hand that a character entered an instance. The game does not tell addons this count, so the
/// tracker only knows the entries the player logs.
/// </summary>
[Command]
public record LogInstanceEntry(WorkspaceId WorkspaceId, CharacterId CharacterId, string Instance, DateTimeOffset EnteredAt) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && WorkspaceId != WorkspaceId.NotSet
        ? InstanceTrackerId.For(WorkspaceId)
        : EventSourceId.Unspecified;

    public Result<InstanceEntryLogged, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? new InstanceEntryLogged(WorkspaceId, CharacterId, Instance.Trim(), EnteredAt)
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);
}

public class LogInstanceEntryValidator : CommandValidator<LogInstanceEntry>
{
    public LogInstanceEntryValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Instance).NotEmpty().MaximumLength(96);
        RuleFor(command => command.EnteredAt).NotEqual(default(DateTimeOffset));
    }
}

/// <summary>
/// A character entered an instance at the given time. The entry time is the player's statement and can
/// differ from when it was logged, which is the event's occurred time.
/// </summary>
[EventType("instance-entry-logged")]
public record InstanceEntryLogged(WorkspaceId WorkspaceId, CharacterId CharacterId, string Instance, DateTimeOffset EnteredAt);
