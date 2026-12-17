using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Notifications.AlertHistory.Recording.for_RecordAlertFired;

public class when_validating_the_alert_kind
{
    [Theory]
    [InlineData("weekly-review", true)]
    [InlineData("unknown", false)]
    public void should_accept_the_weekly_review_kind_but_refuse_unknown_kinds(string kind, bool expected)
    {
        var command = new RecordAlertFired(WorkspaceId.New(), new("2026-12-07"), new(kind),
            new("Your week"), new("2 levels gained"), null, DateTimeOffset.UnixEpoch);
        new RecordAlertFiredValidator().Validate(command).IsValid.ShouldEqual(expected);
    }
}
