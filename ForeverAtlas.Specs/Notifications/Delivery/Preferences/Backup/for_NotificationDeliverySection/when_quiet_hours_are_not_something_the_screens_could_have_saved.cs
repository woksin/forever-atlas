using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Notifications.Delivery.Preferences.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Notifications.Delivery.Preferences.Backup.for_NotificationDeliverySection;

public class when_quiet_hours_are_not_something_the_screens_could_have_saved
{
    [Theory]
    [InlineData(1320, 420, 0)]
    [InlineData(1440, 420, 127)]
    public void should_refuse_the_whole_file(int startMinute, int endMinute, int daysMask)
    {
        var section = new NotificationDeliverySection(Substitute.For<IReadModels>());
        var value = JsonSerializer.SerializeToElement(new { quietEnabled = true, startMinute, endMinute, daysMask, groupingEnabled = false });

        var plan = section.Restore(value, BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));

        (!plan.Events.Any() && !string.IsNullOrEmpty(plan.Refusal)).ShouldBeTrue();
    }
}
