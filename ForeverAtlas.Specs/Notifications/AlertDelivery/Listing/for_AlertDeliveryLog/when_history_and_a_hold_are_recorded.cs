using ForeverAtlas.Notifications.AlertDelivery.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Notifications.AlertDelivery.Listing.for_AlertDeliveryLog;

public class when_history_and_a_hold_are_recorded
{
    [Theory]
    [InlineData("quiet-hours", -1, "agenda", "reminder:1", new[] { "quiet-hours" })]
    [InlineData("quiet-hours", 23, "agenda", "reminder:1", new[] { "shown", "quiet-hours" })]
    [InlineData("permission-blocked", -1, "agenda", "reminder:1", new[] { "permission-blocked", "shown" })]
    [InlineData("quiet-hours", -1, "undercuts", "reminder:1", new[] { "quiet-hours", "shown" })]
    [InlineData("quiet-hours", -1, "agenda", "reminder:2", new[] { "quiet-hours", "shown" })]
    public void should_only_hide_history_for_the_same_alert_held_for_quiet_hours_on_the_same_local_day(
        string reason, int firedHoursFromHold, string firedKind, string firedKey, string[] outcomes)
    {
        var oslo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo");
        var workspace = WorkspaceId.New();
        var at = new DateTimeOffset(2026, 12, 17, 0, 30, 0, TimeSpan.Zero);
        var held = new AlertDeliveryLog(new(Guid.NewGuid()), workspace, new("reminder:1"), "agenda", "Reminder due", "Craft", reason, at);
        var fired = new AlertDeliveryLog(new(Guid.NewGuid()), workspace, new(firedKey), firedKind, "Reminder due", "Craft", null, at.AddHours(firedHoursFromHold));

        DeliveryOutcomes.Merge([fired, held], oslo).Select(row => row.Reason ?? "shown").ShouldEqual(outcomes);
    }
}
