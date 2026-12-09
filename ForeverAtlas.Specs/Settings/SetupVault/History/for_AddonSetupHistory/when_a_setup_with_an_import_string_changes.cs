using System.Text.Json;
using Cratis.Chronicle.Events;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_AddonSetupHistory;

public class when_a_setup_with_an_import_string_changes
{
    [Fact]
    public void should_keep_only_the_name_and_revisions_of_the_setup()
    {
        const string importString = "placeholder-import-string";
        const string notes = "placeholder-notes";
        var workspace = WorkspaceId.New();
        var setup = Guid.NewGuid();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        AddonSetupDetails details = new("Raid", "WeakAuras", null, null, null, notes, importString);

        var history = AddonSetupHistory.Reduce(new AddonSetupSaved(workspace, setup, details, null), null, At(3));
        history = AddonSetupHistory.Reduce(new AddonSetupRestored(workspace, setup, details, 3, 3), history, At(4))!;
        history = AddonSetupHistory.Reduce(new AddonSetupRemoved(workspace, setup, "Raid", 3), history, At(5));

        var stored = JsonSerializer.Serialize(history) + JsonSerializer.Serialize(history.ToChanges().Select(change => new { change.Label, change.Touches }));

        stored.Contains(importString).ShouldBeFalse();
        stored.Contains(notes).ShouldBeFalse();
    }
}
