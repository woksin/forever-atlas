namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>
/// A slice's own part of the demo workspace. Discovered through <c>IInstancesOf&lt;IDemoSeed&gt;</c>; the load-demo command appends
/// every seed's events, by ascending <see cref="Position"/>, in its one atomic batch. Nothing central names a slice.
/// </summary>
public interface IDemoSeed
{
    /// <summary>Stable, unique place in the demo batch; preserves today's append order. Gaps of 10 leave room.</summary>
    int Position { get; }

    /// <summary>The events this seed contributes to the demo workspace in <paramref name="context"/>.</summary>
    /// <param name="context">The workspace being created and the values every seed derives from.</param>
    Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context);
}
