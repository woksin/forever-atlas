using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Notifications.Delivery.Preferences.Demo;

/// <summary>The demo's notification delivery preferences: quiet hours at night, weekdays only, grouped.</summary>
public sealed class NotificationDeliveryPreferencesDemoSeed : IDemoSeed
{
    public int Position => 1020;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>(
            [new(context.Workspace, new NotificationDeliveryPreferencesSet(true, 22 * 60, 7 * 60, 0b0111110, true))]);
}
