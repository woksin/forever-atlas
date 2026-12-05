using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_storage_advice : given.two_workspaces
{
    const int OwnItem = 81501;
    const int ForeignItem = 81502;
    StorageObservations _result = null!;

    void Establish()
    {
        Rows(new WorkspaceContents(_granted, false, [_ownCharacter.Value], []),
            new WorkspaceContents(_foreign, false, [_foreignCharacter.Value], []));
        Rows(Character(_ownCharacter, _granted, "Alpha", OwnItem), Character(_foreignCharacter, _foreign, "Beta", ForeignItem));
        Rows(Capacity(_ownCharacter, _granted, 2), Capacity(_foreignCharacter, _foreign, 12));
        Rows(new ItemInfo(new(Guid.NewGuid()), _granted, new(OwnItem, _observedAt, "Scrap", Quality: 0, VendorSellCopper: 1)),
            new ItemInfo(new(Guid.NewGuid()), _foreign, new(ForeignItem, _observedAt, "Other scrap", Quality: 0, VendorSellCopper: 20)));
    }

    async Task Because() => _result = await Call(tools => tools.Storage(default));

    [Fact]
    public void should_only_return_the_granted_workspaces_character() =>
        _result.BagCapacity.UntrustedObservations.Single().CharacterId.ShouldEqual(_ownCharacter.Value);

    [Fact]
    public void should_only_return_the_granted_workspaces_vendor_candidate() =>
        _result.VendorCandidates.UntrustedObservations.Single().ItemId.ShouldEqual(OwnItem);

    [Fact]
    public void should_only_return_the_granted_workspaces_consolidation_hint() =>
        _result.Consolidation.UntrustedObservations.Single().ItemId.ShouldEqual(OwnItem);

    [Fact]
    public void should_exclude_keyring_and_specialty_bag_slots_from_general_capacity()
    {
        var bags = _result.BagCapacity.UntrustedObservations.Single();
        (bags.FreeSlots, bags.TotalSlots).ShouldEqual(((int?)4, (int?)24));
    }

    [Fact]
    public void should_list_keyring_and_specialty_bags_separately() =>
        _result.BagCapacity.UntrustedObservations.Single().SpecialContainers.Select(container => container.Id).ToArray().ShouldEqual(new[] { -2, 2 });

    static CharacterDetail Character(CharacterId id, WorkspaceId workspace, string name, int item) =>
        new(id, workspace, name, null, null, 42, null, GameRegion.Unknown, GameRuleset.Unknown, _observedAt, false, [],
            Bags: new(SectionCompleteness.Complete, _observedAt, [new(item, "bag:0:1", 2)]));

    static CharacterStorageCapacity Capacity(CharacterId id, WorkspaceId workspace, int backpackFree) =>
        new(id, workspace, new(_observedAt, new(true,
        [
            new(-2, 32, 28, null, null), new(0, 16, backpackFree, null, null), new(1, 8, 2, 100, 0),
            new(2, 16, 10, 200, 2), new(3, 0, 0, null, null), new(4, 0, 0, null, null)
        ])), null);
}
