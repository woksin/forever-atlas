using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Notifications.Delivery.Preferences.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Notifications.Delivery.Preferences.Demo.for_NotificationDeliveryPreferencesDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new NotificationDeliveryPreferencesDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_play_windows() =>
        new NotificationDeliveryPreferencesDemoSeed().Position.ShouldEqual(1020);

    [Fact] public void should_set_the_demo_preferences_on_the_workspace() =>
        _events.Select(entry => $"{entry.EventSourceId}|{(NotificationDeliveryPreferencesSet)entry.Event}")
            .ShouldEqual(new[] { $"{workspace}|{new NotificationDeliveryPreferencesSet(true, 1320, 420, 0b0111110, true)}" });
}
