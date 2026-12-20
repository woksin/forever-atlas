using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.GuildBank.Changes;

namespace ForeverAtlas.Specs.Inventory.GuildBank.for_GuildBankTabChanges;

public class when_comparing_readings : Specification
{
    static readonly DateTimeOffset _first = DateTimeOffset.UnixEpoch;

    [Fact]
    public void should_report_added_and_removed_counts()
    {
        var older = new GuildBankTab(1, "Materials", _first, [new(1, 100, 3)]);
        var newer = new GuildBankTab(1, "Materials", _first.AddHours(1), [new(1, 200, 7)]);

        GuildBankChangeTimeline.Diff(older, newer).ShouldEqual([new(100, -3), new(200, 7)]);
    }

    [Fact]
    public void should_compare_totals_not_slots_when_stacks_split()
    {
        var older = new GuildBankTab(1, "Materials", _first, [new(1, 100, 9), new(4, 200, 5)]);
        var newer = new GuildBankTab(1, "Materials", _first.AddHours(1), [new(2, 100, 4), new(3, 100, 5), new(5, 200, 2), new(6, 200, 2)]);

        GuildBankChangeTimeline.Diff(older, newer).ShouldEqual([new(200, -1)]);
    }
}
