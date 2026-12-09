using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Backup;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Farming.Sessions.Backup.for_FarmSessionsSection;

public class when_restoring_sessions_of_unavailable_owners_and_routes : Specification
{
    static readonly Guid Active = new("0d0d0d0d-0000-4000-8000-000000000011");
    static readonly Guid Away = new("0d0d0d0d-0000-4000-8000-000000000012");
    static readonly Guid Restored = new("0d0d0d0d-0000-4000-8000-000000000021");
    static readonly Guid Skipped = new("0d0d0d0d-0000-4000-8000-000000000022");
    static readonly Guid MissingVersion = new("0d0d0d0d-0000-4000-8000-000000000031");
    readonly FarmSessionsSection _section = new(null!, null!, null!);
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var started = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new FarmSessionExport(Restored, Active, started, FarmSessionSource.Manual, []) { AuthoredRouteVersionId = MissingVersion },
            new FarmSessionExport(Skipped, Away, started, FarmSessionSource.Manual, [])
        }, JsonSerializerOptions.Web);
        var active = new CharacterId(Active);
        _plan = _section.Restore(value, new BackupRestoreContext
        {
            Workspace = WorkspaceId.New(),
            Character = id => id == Active ? active : null,
            Entered = id => id == Active ? active : null,
            Preload = null
        });
    }

    [Fact]
    public void should_restore_the_session_of_the_available_owner_without_the_unavailable_route_link() =>
        (_plan.Events.Count, _plan.Summaries!.Single().Restored, _plan.Summaries!.Single().Skipped).ShouldEqual((2, 1, 1));

    [Fact]
    public void should_warn_once_for_each_skip_reason() =>
        _plan.Warnings.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ShouldEqualInOrder(
            new[] { (WorkspaceImportWarnings.FarmSessionCharacterUnavailable, 1), (WorkspaceImportWarnings.FarmSessionRouteUnavailable, 1) }
                .OrderBy(pair => pair.Item1).ToArray());

    [Fact]
    public void should_publish_the_restored_session_for_the_journal() =>
        _plan.Published.Keys.ShouldContain($"{FarmSessionsSection.JournalSessionPrefix}{Restored:N}");
}
