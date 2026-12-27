using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Groups.SupplyDrives.Listing;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_SupplyMath;

public class when_adding_up_a_line : Specification
{
    // Each entry is the member, then + for a promise, = for a hand-in or x for a voided hand-in, then the amount.
    [Theory]
    [InlineData("A+20 A=8", 8, 12, 20, 0)]
    [InlineData("A+20 Ax8", 0, 20, 20, 0)]
    [InlineData("A+10 A=12 A+5", 12, 5, 23, 0)]
    [InlineData("A+10 B=10", 10, 10, 20, 0)]
    [InlineData("A=30 B+15", 30, 15, 0, 5)]
    public void should_never_count_a_handed_in_amount_as_promised(string entries, long handedIn, long promised, long open, long extra)
    {
        var need = new SupplyNeed(new(Guid.NewGuid()), 13510, 40);
        var members = new Dictionary<char, GroupMemberId> { ['A'] = new(Guid.NewGuid()), ['B'] = new(Guid.NewGuid()) };
        var recorded = entries.Split(' ').Select(entry => new SupplyEntry(new(Guid.NewGuid()), need.Id, members[entry[0]],
            entry[1] == '+' ? SupplyEntryKind.Promise : SupplyEntryKind.HandIn, int.Parse(entry[2..]), entry[1] == 'x'));
        var otherLine = new SupplyEntry(new(Guid.NewGuid()), new(Guid.NewGuid()), members['A'], SupplyEntryKind.HandIn, 7, false);

        var totals = SupplyMath.Totals(need, [.. recorded, otherLine]);

        (totals.HandedIn, totals.Promised, totals.Open, totals.Extra).ShouldEqual((handedIn, promised, open, extra));
    }
}
