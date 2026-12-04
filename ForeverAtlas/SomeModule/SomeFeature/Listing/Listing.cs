using ForeverAtlas.SomeModule.SomeFeature.Registration;

namespace ForeverAtlas.SomeModule.SomeFeature.Listing;

[ReadModel]
[FromEvent<Registered>]
public record Listing(
    Guid Id,
    SomeName Name,
    [SetFromContext<Registered>(nameof(EventContext.EventSourceId))] EventSourceId EventSourceId)
{
    public static ISubject<IEnumerable<Listing>> AllListings(ForeverAtlasDbContext dbContext) =>
        dbContext.Listings.Observe();
}
