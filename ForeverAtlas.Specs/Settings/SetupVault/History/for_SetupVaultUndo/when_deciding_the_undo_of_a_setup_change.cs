using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.History;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Settings.SetupVault.History.for_SetupVaultUndo;

public class when_deciding_the_undo_of_a_setup_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly Guid setup = Guid.NewGuid();
    static readonly AddonSetupDetails earlier = new("Raid", "DBM", null, null, "Main", null, null);
    static readonly AddonSetupDetails later = new("Raid two", "DBM", null, null, "Alt", null, null);

    static AddonSetupHistoryEntry Change(ulong? before, ulong? after) => new(9, DateTimeOffset.UnixEpoch, setup, "Raid", before, after);

    static AddonSetupVault Vault(params AddonSetupEntry[] entries) => new(workspace, entries);

    static Task<(object? Compensation, UndoProblem? Problem)> Decide(
        AddonSetupHistoryEntry change, AddonSetupVault? vault, AddonSetupDetails? prior = null, bool isDemo = false, Guid? stream = null) =>
        SetupVaultUndo.Decide(
            stream ?? workspace.Value, workspace, isDemo, change,
            () => Task.FromResult(vault),
            (entry, revision) => Task.FromResult(entry == setup && revision == change.Before ? prior : null));

    [Fact]
    public async Task should_remove_the_setup_when_the_change_first_saved_it()
    {
        var (compensation, problem) = await Decide(Change(null, 4), Vault([new(setup, 4, later)]));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new AddonSetupRemoved(workspace, setup, later.Name, 4));
    }

    [Fact]
    public async Task should_reinstate_the_earlier_revision_when_a_save_replaced_it()
    {
        var (compensation, problem) = await Decide(Change(3, 4), Vault([new(setup, 4, later)]), earlier);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new AddonSetupRestored(workspace, setup, earlier, 3, 4));
    }

    [Fact]
    public async Task should_reinstate_the_earlier_revision_when_the_change_removed_the_setup()
    {
        var (compensation, problem) = await Decide(Change(3, null), Vault(), earlier);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new AddonSetupRestored(workspace, setup, earlier, 3, null));
    }

    [Theory]
    [InlineData("revision moved")]
    [InlineData("setup back after removal")]
    [InlineData("earlier revision unreadable")]
    [InlineData("vault full")]
    [InlineData("demo workspace")]
    [InlineData("another stream")]
    [InlineData("first save gone")]
    public async Task should_refuse_without_a_compensation(string reason)
    {
        var full = Enumerable.Range(0, AddonSetupDetails.MaximumEntries).Select(index => new AddonSetupEntry(Guid.NewGuid(), (ulong)(100 + index), earlier)).ToArray();
        var (compensation, problem) = reason switch
        {
            "revision moved" => await Decide(Change(3, 4), Vault([new(setup, 7, later)]), earlier),
            "setup back after removal" => await Decide(Change(3, null), Vault([new(setup, 7, later)]), earlier),
            "earlier revision unreadable" => await Decide(Change(3, 4), Vault([new(setup, 4, later)])),
            "vault full" => await Decide(Change(3, null), Vault(full), earlier),
            "demo workspace" => await Decide(Change(null, 4), Vault([new(setup, 4, later)]), isDemo: true),
            "another stream" => await Decide(Change(null, 4), Vault([new(setup, 4, later)]), stream: Guid.NewGuid()),
            _ => await Decide(Change(null, 4), null)
        };

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
