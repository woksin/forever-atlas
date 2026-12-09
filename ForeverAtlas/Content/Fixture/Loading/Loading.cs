using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Content.Timeline.Rescheduling;

namespace ForeverAtlas.Content.Fixture.Loading;

/// <summary>
/// The events still missing for the fixture timeline; empty when everything is already loaded.
/// </summary>
public record ContentFixturePlan(IReadOnlyList<EventForEventSourceId> Events);

/// <summary>
/// Loads a synthetic content timeline so the screens can be explored. Every row is flagged as fixture and
/// links to <c>example.invalid</c>. Loading again only adds what is missing, such as a newer fixture level shift.
/// </summary>
[Command]
public record LoadContentFixture
{
    const string Reviewer = "Fixture reviewer";

    public async Task<IEnumerable<EventForEventSourceId>> Handle(ICommandPipeline pipeline, TimeProvider clock, CancellationToken cancellationToken) =>
        (await MissingSeeds(clock.GetUtcNow(), pipeline, cancellationToken)).Events;

    // Each presence check is a protected read of that fact's own source, so a concurrent load cannot add it twice.
    internal static async Task<ContentFixturePlan> MissingSeeds(DateTimeOffset now, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var events = new List<EventForEventSourceId>();
        foreach (var seed in Seeds(now))
        {
            if (!await new CheckContentFixtureFact(seed.FactId).IsLoaded(pipeline, cancellationToken))
            {
                events.AddRange(seed.Events);
            }
        }

        return new ContentFixturePlan(events);
    }

    static IEnumerable<FixtureSeed> Seeds(DateTimeOffset now)
    {
        var latestShift = ContentFixture.ShiftHourAtOrBefore(now);
        for (var shift = latestShift - (2 * ContentFixture.ShiftPeriodHours); shift <= latestShift; shift += ContentFixture.ShiftPeriodHours)
        {
            var effective = ContentFixture.InstantOfHour(shift);
            yield return Seed(
                $"shift-{shift}",
                $"Fixture hotfix note {shift / ContentFixture.ShiftPeriodHours} (synthetic)",
                effective.AddDays(-3),
                new(default!, ContentFactKind.DropChange, "Synthetic: supply of fixture herb A changes level", [ContentFixture.HerbA], effective, FactProposer.Human, ConfidenceClass.High, true),
                new ContentFactVerified(Reviewer, effective.AddDays(-2), effective));
        }

        var release = now.AddDays(10);
        yield return Seed(
            "release-wing-1",
            "Fixture release schedule (synthetic)",
            now.AddDays(-6),
            new(default!, ContentFactKind.Release, "Synthetic: fixture content wing 1 opens", [ContentFixture.Wing1], release, FactProposer.Human, ConfidenceClass.Medium, true),
            new ContentFactVerified(Reviewer, now.AddDays(-5), release),
            new ContentReleaseRescheduled(release, release.AddDays(7), "Fixture rule: one UTC instant for every region", Reviewer));

        yield return Seed(
            "recipe-bar-b",
            "Fixture recipe note (synthetic)",
            now.AddDays(-1),
            new(default!, ContentFactKind.RecipeChange, "Synthetic: fixture recipe bar B needs more ore", [ContentFixture.RecipeBarB], now.AddDays(5), FactProposer.Rule, ConfidenceClass.Low, true));

        yield return Seed(
            "restriction-cloth-c",
            "Fixture forum post (synthetic)",
            now.AddDays(-9),
            new(default!, ContentFactKind.Restriction, "Synthetic: fixture cloth C becomes unsellable", [ContentFixture.ClothC], null, FactProposer.Rule, ConfidenceClass.Low, true),
            new ContentFactRejected(Reviewer, FactRejectionReason.NotSupportedBySource));
    }

    static FixtureSeed Seed(string name, string headline, DateTimeOffset publishedAt, ContentFactProposed proposed, params object[] reviewEvents)
    {
        var announcementId = new AnnouncementId(IdFor($"announcement:{name}"));
        var factId = new FactId(IdFor($"fact:{name}"));
        var announcement = new ContentAnnouncementObserved(
            $"https://example.invalid/fixture/{name}", headline, publishedAt, publishedAt, ContentFixture.Scope, ContentFixture.Scope, null, true);
        return new(factId,
        [
            new(announcementId, announcement),
            new(factId, proposed with { AnnouncementId = announcementId }),
            .. reviewEvents.Select(reviewEvent => new EventForEventSourceId(factId, reviewEvent))
        ]);
    }

    static Guid IdFor(string name)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"forever-atlas:content-fixture:{name}")).AsSpan(0, 16);
        // RFC 9562 custom UUID (version 8), with the standard UUID variant.
        bytes[6] = (byte)((bytes[6] & 0x0F) | 0x80);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    record FixtureSeed(FactId FactId, IReadOnlyList<EventForEventSourceId> Events);
}
