using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_SupplyMath;

public class when_a_member_is_forgotten : Specification
{
    SupplyLineRow _before = null!;
    SupplyLineRow _after = null!;

    void Because()
    {
        var need = new SupplyNeed(new(Guid.NewGuid()), 13510, 40);
        var member = new GroupMemberId(Guid.NewGuid());
        var book = new SupplyDriveBook(WorkspaceId.New(), [new(new(Guid.NewGuid()), "Flasks", "2027-01-08", false, [need],
            [new(new(Guid.NewGuid()), need.Id, member, SupplyEntryKind.Promise, 20, false),
                new(new(Guid.NewGuid()), need.Id, member, SupplyEntryKind.HandIn, 8, false)], [])]);
        _before = SupplyDrivesPage.View(book, [new(member, "Kari", 0)], null).Drives.Single().Lines.Single();
        _after = SupplyDrivesPage.View(book, [], null).Drives.Single().Lines.Single();
    }

    [Fact] void should_show_the_label_while_the_member_is_known() => _before.Entries.Select(row => row.Label).ShouldEqual(["Kari", "Kari"]);
    [Fact] void should_show_a_forgotten_member() => _after.Entries.Select(row => row.Label).ShouldEqual(["Forgotten member", "Forgotten member"]);
    [Fact] void should_keep_the_totals() => (_after.Totals.HandedIn, _after.Totals.Promised, _after.Totals.Open).ShouldEqual((8L, 12L, 20L));
    [Fact] void should_say_that_unread_own_stock_is_unknown() => _after.OwnStock.ShouldEqual(new(null, false, null));
}
