namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>The demo's older auction listing snapshots; <see cref="DemoAuctionHistory"/> keeps the return-mail examples that match them.</summary>
public sealed class DemoAuctionHistorySeed : IDemoSeed
{
    public int Position => 600;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult(DemoAuctionHistory.Events(context.Workspace, context.Export));
}
