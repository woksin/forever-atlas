using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_OwnStock;

public class when_counting_an_item : Specification
{
    const int Flask = 13510;
    const int Other = 2589;
    static readonly DateTimeOffset _now = new(2027, 1, 8, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _yesterday = _now.AddDays(-1);
    static readonly DateTimeOffset _lastWeek = _now.AddDays(-8);

    [Fact]
    void should_be_unknown_without_characters() => Count().ShouldEqual(new(null, false, null));

    [Fact]
    void should_be_unknown_when_a_bank_was_not_read() =>
        Count(Character(Section(_yesterday, Other), null)).ShouldEqual(new(null, false, null));

    [Fact]
    void should_be_a_minimum_when_only_a_part_was_read() =>
        Count(Character(Section(_yesterday, Flask) with { Completeness = SectionCompleteness.Partial }, null)).ShouldEqual(new(3, false, _yesterday));

    [Fact]
    void should_be_zero_only_when_everything_was_read() =>
        Count(Character(Section(_yesterday, Other), Section(_lastWeek, Other))).ShouldEqual(new(0, true, _lastWeek));

    [Fact]
    void should_have_the_age_of_the_oldest_reading_that_holds_the_item() =>
        Count(Character(Section(_yesterday, Flask), Section(_now, Flask)), Character(Section(_lastWeek, Other), Section(_lastWeek, Other)))
            .ShouldEqual(new(6, true, _yesterday));

    [Fact]
    void should_ignore_a_reading_from_the_future() =>
        Count(Character(Section(_now.AddHours(1), Flask), Section(_yesterday, Other))).ShouldEqual(new(null, false, null));

    [Fact]
    void should_not_count_mail() =>
        Count(Character(Section(_yesterday, Other), Section(_yesterday, Other)) with { Mail = Section(_yesterday, Flask) }).ShouldEqual(new(0, true, _yesterday));

    static OwnStock Count(params CharacterDetail[] characters) => OwnStock.For(AccountSnapshot.From(characters, [], [], [], _now), Flask);

    static InventorySection Section(DateTimeOffset observedAt, int itemId) =>
        new(SectionCompleteness.Complete, observedAt, [new(itemId, InventoryLocation.Bags, 3)]);

    static CharacterDetail Character(InventorySection? bags, InventorySection? bank) =>
        new(CharacterId.New(), WorkspaceId.New(), new("Someone"), null, null, null, null, new("eu"), new("forever"), _now, false, [], Bags: bags, Bank: bank);
}
