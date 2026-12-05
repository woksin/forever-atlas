using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoAuctionHistory
{
    internal static ExportedAuctionMail ReturnMail(DateTimeOffset now, DateTimeOffset observedAt) =>
        new(SectionCompleteness.Partial, observedAt, [])
        {
            Version = ExportedAuctionMail.CurrentVersion,
            Returns = [.. Examples(now).Select(example => new ObservedAuctionReturn(example.RecordId, example.Kind,
                DemoObservations.WandName, Wand, example.ReturnSeenAt, example.ReturnSeenAt.AddDays(30)))]
        };

    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, AccountExport export)
    {
        var tailor = CharacterId.For(workspace, export.AccountAlias, Aster);
        var batch = ImportBatchId.For(workspace, export.BatchId);
        foreach (var example in Examples(export.ExportedAt))
        {
            // These older snapshots are retained in the listing log without replacing the current auction section.
            yield return new(tailor, new AuctionListingsObserved(batch, SectionCompleteness.Partial, example.ListingSeenAt,
                [new(Wand, 1, example.AuctionId, example.BuyoutCopper, example.ListingSeenAt.AddDays(1))], export.Source.Id.Value));
        }
    }

    // The buyouts straddle the earlier fixture ask of 120c. Separate the listings by more than the match window:
    // return mail has no listing ID or stack size. The sample evidence is not used for estimates.
    static ReturnExample[] Examples(DateTimeOffset now) =>
    [
        new("sample-auction-expired", AuctionMailKind.Expired, 9952013, 100, now.AddDays(-6), now.AddDays(-5)),
        new("sample-auction-cancelled", AuctionMailKind.Cancelled, 9952014, 150, now.AddDays(-1).AddHours(-1), now.AddDays(-1))
    ];

    sealed record ReturnExample(string RecordId, AuctionMailKind Kind, long AuctionId, long BuyoutCopper,
        DateTimeOffset ListingSeenAt, DateTimeOffset ReturnSeenAt);
}
