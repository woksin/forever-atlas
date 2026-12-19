using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertDelivery.Listing;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Notifications.AlertDelivery.Recording;

public record AlertHoldReason(string Value) : ConceptAs<string>(Value)
{
    internal static bool IsValid(AlertHoldReason? reason) => reason?.Value is "quiet-hours" or "permission-blocked";
}

[Command]
public record RecordAlertHeldBack(
    WorkspaceId WorkspaceId,
    [property: NotAudited] AlertKey Key,
    AlertKind Kind,
    AlertHoldReason Reason,
    [property: NotAudited] AlertTitle Title,
    [property: NotAudited] AlertDetail Detail,
    CharacterId? CharacterId,
    DateTimeOffset At,
    int LocalOffsetMinutes) : ICanProvideEventSourceId
{
    // Arc sends browser dates as UTC. Use the caller's offset at the occurrence to address its local day.
    internal static bool IsValidOffset(DateTimeOffset at, int minutes)
    {
        var localTicks = at.UtcTicks + TimeSpan.TicksPerMinute * minutes;
        return minutes is >= -840 and <= 840 && localTicks >= 0 && localTicks <= DateTimeOffset.MaxValue.Ticks;
    }

    DateTimeOffset LocalAt() => At.ToOffset(TimeSpan.FromMinutes(LocalOffsetMinutes));

    public EventSourceId GetEventSourceId() => WorkspaceId is not null && Key?.Value is not null && Kind?.Value is not null && Reason?.Value is not null && IsValidOffset(At, LocalOffsetMinutes)
        ? IdForDay()
        : EventSourceId.Unspecified;

    AlertId IdForDay() => new(ObservationIdentifier.For("browser-alert-held-back", WorkspaceId,
        Key.Value, Kind.Value, Reason.Value, FormattableString.Invariant($"{LocalAt():yyyy-MM-dd}")));

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        AlertDeliveryLog? existing, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
        }

        if (CharacterId is not null && !WorkspaceContents.OwnsCharacter(workspace, CharacterId))
        {
            return ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);
        }

        if (existing is not null)
        {
            return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        }

        var id = IdForDay();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            new(id, new AlertHeldBack(WorkspaceId, Key, Kind.Value, Reason.Value, LocalAt(), Title.Value, Detail.Value)),
            new(WorkspaceId, new WorkspaceAlertIndexed(id))
        ]);
    }
}

public class RecordAlertHeldBackValidator : CommandValidator<RecordAlertHeldBack>
{
    public RecordAlertHeldBackValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<AlertKey>(command => command.Key).Must(key => key?.Value is { Length: <= 1024 } value && !string.IsNullOrWhiteSpace(value))
            .WithMessage("An alert key of up to 1024 characters is required.");
        RuleFor<AlertKind>(command => command.Kind).Must(AlertKind.IsValid);
        RuleFor<AlertHoldReason>(command => command.Reason).Must(AlertHoldReason.IsValid);
        RuleFor<AlertTitle>(command => command.Title).Must(title => title?.Value is { Length: <= 160 } value && !string.IsNullOrWhiteSpace(value));
        RuleFor<AlertDetail>(command => command.Detail).Must(detail => detail?.Value is { Length: <= 2048 } value && !string.IsNullOrWhiteSpace(value));
        RuleFor<CharacterId?>(command => command.CharacterId).NotEqual(CharacterId.NotSet);
        RuleFor(command => command.At).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.LocalOffsetMinutes).Must((command, value) => RecordAlertHeldBack.IsValidOffset(command.At, value));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("browser-alert-held-back")]
[Unique("browser-alert-held-back")]
public record AlertHeldBack(WorkspaceId WorkspaceId, AlertKey Key, string Kind, string Reason, DateTimeOffset At, string Title, string Detail);
