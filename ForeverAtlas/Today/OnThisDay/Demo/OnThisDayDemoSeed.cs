using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Importing;

namespace ForeverAtlas.Today.OnThisDay.Demo;

public sealed class OnThisDayDemoSeed : IDemoSeed
{
    public int Position => 420;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>(
        [
            new(context.Character("demo-quill"), new JourneyMomentsRecorded(null,
            [
                new("sample-visit-elwynn", JourneyMomentKind.ZoneFirstVisited, context.Now.AddMonths(-12), "Elwynn Forest", null, null),
                new("sample-visit-westfall", JourneyMomentKind.ZoneFirstVisited, context.Now.AddMonths(-1), "Westfall", null, null)
            ]))
        ]);
}
