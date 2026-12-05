using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Selling.Outcomes;

public class when_reading_selling_evidence_at_a_cutoff : Specification
{
    [Fact]
    public async Task should_exclude_untracked_and_late_imports_and_keep_the_first_timestamp_on_retry()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Market"] = $"Data Source={Path.Combine(directory.FullName, "market.db")}"
            }).Build();
            var analytics = new MarketAnalyticsStore(config);
            var clock = new SellingEvidenceClock(analytics);
            var workspace = WorkspaceId.New();
            var character = new CharacterId(Guid.NewGuid());
            var cutoff = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
            var known = Row();
            var late = Row();
            var old = Row();
            var returned = new ReturnedAuctionMail(new(Guid.NewGuid()), workspace, character, AuctionMailKind.Expired,
                "Item", 1, cutoff.AddDays(-2), false);
            var evidence = new AuctionOutcomeHistory.OutcomeEvidence(new(workspace, false, [character.Value], []),
                new(workspace, [new("source", character, "journalator", [known, late, old])]), [], [returned]);
            await clock.Record(workspace, SellingEvidenceClock.Journalator, [known.Key], cutoff, CancellationToken.None);
            await clock.Record(workspace, SellingEvidenceClock.Journalator, [known.Key, late.Key], cutoff.AddTicks(1), CancellationToken.None);
            await clock.Record(workspace, SellingEvidenceClock.AtlasMail, [returned.Id.Value], cutoff.AddTicks(1), CancellationToken.None);

            var at = await clock.KnownAt(evidence, cutoff, CancellationToken.None);
            at.Book!.Logs.Single().Rows.Single().Key.ShouldEqual(known.Key);
            at.Returns.ShouldBeEmpty();
            var after = await clock.KnownAt(evidence, cutoff.AddTicks(1), CancellationToken.None);
            after.Book!.Logs.Single().Rows.Length.ShouldEqual(2);
            after.Returns.Single().Id.ShouldEqual(returned.Id);

            await new AnalyticsBookHistory(analytics).DeleteWorkspace(workspace, CancellationToken.None);
            await clock.Record(workspace, SellingEvidenceClock.Journalator, [known.Key], cutoff, CancellationToken.None);
            var erased = await clock.KnownAt(evidence, cutoff, CancellationToken.None);
            erased.Book!.Logs.ShouldBeEmpty();

            JournalatorLogRow Row() => new(Guid.NewGuid(), JournalatorRowKind.AuctionSale, cutoff.AddDays(-2), "Item", 1, 1);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            directory.Delete(recursive: true);
        }
    }
}
