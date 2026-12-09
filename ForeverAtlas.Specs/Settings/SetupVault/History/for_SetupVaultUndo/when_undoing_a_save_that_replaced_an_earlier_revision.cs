using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Types;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_SetupVaultUndo;

public class when_undoing_a_save_that_replaced_an_earlier_revision : Specification
{
    readonly CommandScenario<UndoChange> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly Guid _entry = Guid.NewGuid();
    readonly AddonSetupDetails _earlier = new("Raid", "DBM", null, null, "Main", null, null);
    ulong _earlierRevision;
    ulong _replacedRevision;
    CommandResult _result = null!;

    async Task Establish()
    {
        _scenario.Clock(DateTimeOffset.UnixEpoch);
        // Arc's scenario log wrapper does not forward GetPage; the same store's log supports it.
        _scenario.Services.Replace(ServiceDescriptor.Singleton<IEventLog>(services => services.GetRequiredService<IEventStore>().EventLog));
        _scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new AddonSetupChangeSource()));
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new AddonSetupSaved(_workspace, _entry, _earlier, null));
        _earlierRevision = (await _scenario.EventLog.GetTailSequenceNumber(_workspace)).Value;
        _scenario.Given.ForEventSource(_workspace).Events(
            new AddonSetupSaved(_workspace, _entry, _earlier with { ProfileName = "Alt" }, _earlierRevision));
        _replacedRevision = (await _scenario.EventLog.GetTailSequenceNumber(_workspace)).Value;
    }

    async Task Because() => _result = await _scenario.Execute(new UndoChange(_workspace, (long)_replacedRevision, _workspace.Value));

    async Task Destroy() => await _scenario.DisposeAsync();

    [Fact]
    public void should_undo_the_save() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_the_exact_earlier_revision_and_mark_the_save_as_undone() =>
        _scenario.ShouldHaveAppendedEventsInOrder(
            new AddonSetupRestored(_workspace, _entry, _earlier, _earlierRevision, _replacedRevision),
            new StreamChangeUndone((long)_replacedRevision));
}
