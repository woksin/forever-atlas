using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Notifications.Delivery.Preferences;

[Command]
public record SetNotificationDeliveryPreferences(
    WorkspaceId WorkspaceId, bool QuietEnabled, int StartMinute, int EndMinute, int DaysMask, bool GroupingEnabled)
{
    public Result<NotificationDeliveryPreferencesSet, ValidationResult> Handle(WorkspaceContents? workspace) =>
        workspace is { IsDeleted: false, IsDemo: false }
            ? new NotificationDeliveryPreferencesSet(QuietEnabled, StartMinute, EndMinute, DaysMask, GroupingEnabled)
            : ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
}

public class SetNotificationDeliveryPreferencesValidator : CommandValidator<SetNotificationDeliveryPreferences>
{
    public SetNotificationDeliveryPreferencesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.StartMinute).InclusiveBetween(0, 1439);
        RuleFor(command => command.EndMinute).InclusiveBetween(0, 1439);
        RuleFor(command => command.DaysMask).InclusiveBetween(0, 127);
        When(command => command.QuietEnabled, () =>
        {
            RuleFor(command => command.DaysMask).NotEqual(0);
            RuleFor(command => command.EndMinute).NotEqual(command => command.StartMinute);
        });
    }
}

/// <summary>Quiet hours use local minutes after midnight and a weekday mask with Sunday in bit 0.</summary>
[EventType("notification-delivery-preferences-set")]
public record NotificationDeliveryPreferencesSet(bool QuietEnabled, int StartMinute, int EndMinute, int DaysMask, bool GroupingEnabled);

[ReadModel]
public record NotificationDeliveryPreferences(
    WorkspaceId Id, bool QuietEnabled, int StartMinute, int EndMinute, int DaysMask, bool GroupingEnabled)
{
    public static ISubject<IEnumerable<NotificationDeliveryPreferences>> NotificationDeliveryForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<NotificationDeliveryPreferences>(preferences => preferences.Id == workspaceId);

    public static NotificationDeliveryPreferences Reduce(NotificationDeliveryPreferencesSet set, NotificationDeliveryPreferences? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.QuietEnabled, set.StartMinute, set.EndMinute, set.DaysMask, set.GroupingEnabled);

    public static NotificationDeliveryPreferences? Reduce(WorkspaceDeleted deleted, NotificationDeliveryPreferences? current) => null;
}

/// <summary>Portable workspace policy only; excludes browser permissions, delivery history and pending summaries.</summary>
public record NotificationDeliveryExport(bool QuietEnabled, int StartMinute, int EndMinute, int DaysMask, bool GroupingEnabled)
{
    public static NotificationDeliveryExport From(NotificationDeliveryPreferences preferences) =>
        new(preferences.QuietEnabled, preferences.StartMinute, preferences.EndMinute, preferences.DaysMask, preferences.GroupingEnabled);
}
