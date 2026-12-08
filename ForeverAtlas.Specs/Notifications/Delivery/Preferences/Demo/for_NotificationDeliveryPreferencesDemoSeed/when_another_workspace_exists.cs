using ForeverAtlas.Notifications.Delivery.Preferences.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Notifications.Delivery.Preferences.Demo.for_NotificationDeliveryPreferencesDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new NotificationDeliveryPreferencesDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Contains(otherWorkspace.ToString()).ShouldBeFalse();
}
