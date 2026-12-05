using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Notifications.AlertHistory.Recording;

[Command]
public record RecordAlertFired(
    WorkspaceId WorkspaceId,
    [property: NotAudited] AlertKey Key,
    string Kind,
    [property: NotAudited] string Title,
    [property: NotAudited] string Detail,
    CharacterId? CharacterId,
    DateTimeOffset FiredAt) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && Kind is not null && Key?.Value is not null
        ? AlertId.For(WorkspaceId, Kind, Key)
        : EventSourceId.Unspecified;

    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle(
        FiredAlert? existing, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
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

        var id = AlertId.For(WorkspaceId, Kind, Key);
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            new(id, new AlertFired(WorkspaceId, Key, Kind, Title, Detail, CharacterId, FiredAt)),
            new(WorkspaceId, new WorkspaceAlertIndexed(id))
        ]);
    }
}

public class RecordAlertFiredValidator : CommandValidator<RecordAlertFired>
{
    public RecordAlertFiredValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Key).Must(key => key?.Value is { Length: <= 1024 } value && !string.IsNullOrWhiteSpace(value))
            .WithMessage("An alert key of up to 1024 characters is required.");
        RuleFor(command => command.Kind).Must(kind => kind is "agenda" or "market-alerts" or "opportunities" or "undercuts");
        RuleFor(command => command.Title).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Detail).NotEmpty().MaximumLength(2048);
        RuleFor(command => command.CharacterId).NotEqual(CharacterId.NotSet);
        RuleFor(command => command.FiredAt).NotEqual(default(DateTimeOffset));
    }
}

[EventType("browser-alert-fired")]
public record AlertFired(WorkspaceId WorkspaceId, AlertKey Key, string Kind, string Title, string Detail, CharacterId? CharacterId, DateTimeOffset FiredAt);

[EventType("workspace-browser-alert-indexed")]
public record WorkspaceAlertIndexed(AlertId AlertId);

/// <summary>Streams to remove during workspace deletion, even if the history projection has not caught up.</summary>
[ReadModel]
public record WorkspaceAlertIndex(WorkspaceId Id, Guid[] AlertIds)
{
    public static WorkspaceAlertIndex Reduce(WorkspaceAlertIndexed indexed, WorkspaceAlertIndex? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), []);
        return current.AlertIds.Contains(indexed.AlertId.Value)
            ? current
            : current with { AlertIds = [.. current.AlertIds, indexed.AlertId.Value] };
    }

    public static WorkspaceAlertIndex? Reduce(WorkspaceDeleted deleted, WorkspaceAlertIndex? current) => null;
}
