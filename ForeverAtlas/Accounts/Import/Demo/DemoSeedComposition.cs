namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>Orders demo seeds by their declared position, so the atomic batch keeps one exact order.</summary>
internal static class DemoSeedComposition
{
    internal static async Task<IEnumerable<EventForEventSourceId>> Compose(IEnumerable<IDemoSeed> seeds, DemoSeedContext context)
    {
        var ordered = seeds.OrderBy(seed => seed.Position).ToArray();
        for (var index = 1; index < ordered.Length; index++)
        {
            if (ordered[index].Position == ordered[index - 1].Position)
            {
                throw new InvalidOperationException(
                    $"Demo seeds {ordered[index - 1].GetType().FullName} and {ordered[index].GetType().FullName} share position {ordered[index].Position}.");
            }
        }

        var events = new List<EventForEventSourceId>();
        foreach (var seed in ordered)
        {
            events.AddRange(await seed.Seed(context));
        }

        return events;
    }
}
