using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.for_ImportTranslation;

public class when_translating_auction_posts : Specification
{
    readonly WorkspaceId _workspace = new(Guid.NewGuid());
    readonly DateTimeOffset _postedAt = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    ObservedAuctionPost _post = null!;
    AccountExport _export = null!;

    void Establish()
    {
        _post = new()
        {
            ItemId = 2770,
            Quantity = 5,
            DurationHours = 24,
            StartCopper = 100,
            BuyoutCopper = 500,
            DepositCopper = 20,
            PostedAt = _postedAt,
            LowestAskCopper = 125
        };
        _export = Export("export:one", _postedAt, [_post, _post]);
    }

    [Fact]
    public void should_record_each_confirmed_stack_on_its_character()
    {
        var entry = ImportTranslation.Translate(_workspace, _export, isDemo: false).Single(entry => entry.Event is AuctionPostsObserved);
        entry.EventSourceId.ShouldEqual((EventSourceId)CharacterId.For(_workspace, _export.AccountAlias, "source-key"));
        ((AuctionPostsObserved)entry.Event).Posts.ShouldEqual([_post, _post]);
    }

    [Fact]
    public void should_only_record_newer_confirmations_in_a_later_batch()
    {
        var first = new ImportAccountExport(_workspace, _export).Translate(new(true, [], [])).ToArray();
        var indexed = first.Select(entry => entry.Event).OfType<WorkspaceImportIndexed>().Single();
        var newer = _post with { PostedAt = _postedAt.AddMinutes(1), BuyoutCopper = 600 };
        var next = new ImportAccountExport(_workspace, Export("export:two", newer.PostedAt, [_post, _post, newer]));

        next.Translate(new(true, [], [], AuctionPosts: indexed.AuctionPosts)).Select(entry => entry.Event)
            .OfType<AuctionPostsObserved>().Single().Posts.ShouldEqual([newer]);
    }

    AccountExport Export(string batchId, DateTimeOffset exportedAt, ObservedAuctionPost[] posts) => new(
        1, batchId, "fixture-device", "fixture-account", new("forever-atlas-addon", "1", 1),
        new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), exportedAt,
        [new("source-key", "Fixture Priest", "Priest", null, 12, null, exportedAt,
            new() { AuctionPosts = new(SectionCompleteness.Partial, exportedAt, posts) })]);
}
