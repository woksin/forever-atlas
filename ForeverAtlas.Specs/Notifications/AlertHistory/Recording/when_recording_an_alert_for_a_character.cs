using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Listing;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Notifications.AlertHistory.Recording;

public class when_recording_an_alert_for_a_character : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_reject_a_foreign_character_even_if_the_alert_was_already_recorded(bool duplicate)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        var scope = new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var key = new AlertKey("lockout");
        var now = DateTimeOffset.UnixEpoch;
        var command = new RecordAlertFired(scope.Id, key, new("agenda"), new("Title"), new("Detail"), new(owner.CharacterIds.Single()), now);
        var existing = duplicate ? new FiredAlert(AlertId.For(scope.Id, "agenda", key), scope.Id, key, "agenda", "Title", "Detail", null, now) : null;

        var result = command.Handle(existing, scope);

        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.CharacterId), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }
}
