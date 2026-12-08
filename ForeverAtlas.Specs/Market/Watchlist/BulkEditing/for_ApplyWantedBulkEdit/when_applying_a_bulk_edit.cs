using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.BulkEditing;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Market.Watchlist.BulkEditing.for_ApplyWantedBulkEdit;

public class when_applying_a_bulk_edit : Specification
{
    const int Cloth = 2589;
    const int Herb = 13463;
    const int Unobserved = 765;

    [Fact]
    public async Task should_move_each_item_to_the_character_and_append_the_group_marker()
    {
        await using var scenario = new CommandScenario<ApplyWantedBulkEdit>();
        var (workspace, first, second) = GivenTwoCharactersWithWantedItems(scenario);

        var result = await scenario.Execute(
            new(workspace, WantedBulkAction.Move, [new(first, Cloth), new(first, Herb)], second), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemRemoved>(workspace, removed => removed == new WantedItemRemoved(first, Cloth));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemSet>(workspace, set => set == new WantedItemSet(second, Cloth, 500, "for bandages"));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemRemoved>(workspace, removed => removed == new WantedItemRemoved(first, Herb));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemSet>(workspace, set => set == new WantedItemSet(second, Herb, null, null));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, BulkEditRecorded>(workspace, marker => marker.ChangeCount == 4 && marker.StreamIds.Length == 0);
    }

    [Fact]
    public async Task should_remove_each_item_and_append_the_group_marker()
    {
        await using var scenario = new CommandScenario<ApplyWantedBulkEdit>();
        var (workspace, first, _) = GivenTwoCharactersWithWantedItems(scenario);

        var result = await scenario.Execute(
            new(workspace, WantedBulkAction.Remove, [new(first, Cloth), new(first, Herb)]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemRemoved>(workspace, removed => removed == new WantedItemRemoved(first, Cloth));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, WantedItemRemoved>(workspace, removed => removed == new WantedItemRemoved(first, Herb));
        await scenario.ShouldHaveAppendedEvent<ApplyWantedBulkEdit, BulkEditRecorded>(workspace, marker => marker.ChangeCount == 2 && marker.StreamIds.Length == 0);
    }

    [Fact]
    public async Task should_leave_no_fact_when_every_item_is_already_with_the_character()
    {
        await using var scenario = new CommandScenario<ApplyWantedBulkEdit>();
        var (workspace, first, _) = GivenTwoCharactersWithWantedItems(scenario);

        var result = await scenario.Execute(new(workspace, WantedBulkAction.Move, [new(first, Cloth)], first), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    public enum Refusal
    {
        NothingSelected,
        RepeatedRow,
        TooManyRowsToMove,
        NoDestination,
        UnknownDestination,
        NotWanted,
        OwnerOutsideTheWorkspace,
        DestinationAlreadyWantsIt,
        ItemNoLongerObserved
    }

    // One refused row refuses the whole edit, also when another row of it could have been saved.
    [Theory]
    [InlineData(Refusal.NothingSelected, "action")]
    [InlineData(Refusal.RepeatedRow, "action")]
    [InlineData(Refusal.TooManyRowsToMove, "action")]
    [InlineData(Refusal.NoDestination, "workspaceId")]
    [InlineData(Refusal.UnknownDestination, "workspaceId")]
    [InlineData(Refusal.NotWanted, "workspaceId")]
    [InlineData(Refusal.OwnerOutsideTheWorkspace, "workspaceId")]
    [InlineData(Refusal.DestinationAlreadyWantsIt, "wanted")]
    [InlineData(Refusal.ItemNoLongerObserved, "workspaceId")]
    public async Task should_refuse_the_whole_edit_and_append_nothing(Refusal refusal, string member)
    {
        await using var scenario = new CommandScenario<ApplyWantedBulkEdit>();
        var (workspace, first, second) = GivenTwoCharactersWithWantedItems(scenario, destinationWantsTheHerb: true);
        var valid = new WantedBulkRow(first, Cloth);
        var command = refusal switch
        {
            Refusal.NothingSelected => new ApplyWantedBulkEdit(workspace, WantedBulkAction.Remove, []),
            Refusal.RepeatedRow => new(workspace, WantedBulkAction.Remove, [valid, valid]),
            Refusal.TooManyRowsToMove => new(workspace, WantedBulkAction.Move, [.. Enumerable.Range(1, 13).Select(item => new WantedBulkRow(first, item))], second),
            Refusal.NoDestination => new(workspace, WantedBulkAction.Move, [valid]),
            Refusal.UnknownDestination => new(workspace, WantedBulkAction.Move, [valid], CharacterId.New()),
            Refusal.NotWanted => new(workspace, WantedBulkAction.Remove, [valid, new(second, Cloth)]),
            Refusal.OwnerOutsideTheWorkspace => new(workspace, WantedBulkAction.Remove, [valid, new(CharacterId.New(), Cloth)]),
            Refusal.DestinationAlreadyWantsIt => new(workspace, WantedBulkAction.Move, [valid, new(first, Herb)], second),
            _ => new(workspace, WantedBulkAction.Move, [valid, new(first, Unobserved)], second)
        };

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        result.ShouldNotHaveExceptions();
        result.ValidationResults.ShouldContain(finding => finding.Reason == ValidationResultReason.Rule && finding.Members.SequenceEqual([member]));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static (WorkspaceId Workspace, CharacterId First, CharacterId Second) GivenTwoCharactersWithWantedItems(
        CommandScenario<ApplyWantedBulkEdit> scenario, bool destinationWantsTheHerb = false)
    {
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = ReadProtectionMode.On.ToString() }).Build());
        var workspace = WorkspaceId.New();
        var batch = ImportBatchId.New();
        var first = CharacterId.New();
        var second = CharacterId.New();
        object[] history =
        [
            new WorkspaceCreated(new("Personal"), false), new WorkspaceImportIndexed(batch, [first.Value, second.Value]),
            new WantedItemSet(first, Cloth, 500, "for bandages"), new WantedItemSet(first, Herb, null, null),
            new WantedItemSet(first, Unobserved, null, null)
        ];
        scenario.Given.ForEventSource(workspace).Events(
            destinationWantsTheHerb ? [.. history, new WantedItemSet(second, Herb, null, null)] : history);
        foreach (var (character, name) in new[] { (first, "Main"), (second, "Alt") })
        {
            scenario.Given.ForEventSource(character).Events(new CharacterObserved(
                workspace, batch, "account", name.ToLowerInvariant(), name, null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));
        }

        foreach (var (item, name) in new[] { (Cloth, "Linen Cloth"), (Herb, "Dreamfoil") })
        {
            scenario.Given.ForEventSource(ItemInfoId.For(workspace, item)).Events(new ItemInfoObserved(workspace, new(item, DateTimeOffset.UnixEpoch, name, 1)));
        }

        return (workspace, first, second);
    }
}
