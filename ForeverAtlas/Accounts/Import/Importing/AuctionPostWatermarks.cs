using Cratis.Chronicle.EventSequences;

namespace ForeverAtlas.Accounts.Import.Importing;

public record AuctionPostWatermark(CharacterId CharacterId, DateTimeOffset PostedAt);

internal static class AuctionPostWatermarks
{
    internal static (IEnumerable<EventForEventSourceId> Events, AuctionPostWatermark[] Updates) Accept(
        IEnumerable<EventForEventSourceId> observations, AccountExport export, AuctionPostWatermark[]? known)
    {
        if (!export.Characters.Any(character => character.Sections.AuctionPosts is { Posts.Length: > 0 }))
            return (observations, []);
        var latest = (known ?? []).ToDictionary(row => row.CharacterId, row => row.PostedAt);
        List<AuctionPostWatermark> updates = [];
        var events = NewObservations(observations, latest, updates).ToArray();
        return (events, [.. updates]);
    }

    static IEnumerable<EventForEventSourceId> NewObservations(IEnumerable<EventForEventSourceId> observations,
        Dictionary<CharacterId, DateTimeOffset> latest, List<AuctionPostWatermark> updates)
    {
        foreach (var entry in observations)
        {
            if (entry.Event is not AuctionPostsObserved observed)
            {
                yield return entry;
                continue;
            }

            // Advance only after the whole observation, so identical stacks in a single multisell are not collapsed.
            var character = new CharacterId(Guid.Parse(entry.EventSourceId.Value));
            var posts = observed.Posts.Where(post => post.PostedAt > latest.GetValueOrDefault(character)).ToArray();
            if (posts.Length == 0) continue;
            latest[character] = posts.Max(post => post.PostedAt);
            updates.Add(new(character, latest[character]));
            yield return new(entry.EventSourceId, observed with { Posts = posts });
        }
    }

    internal static AuctionPostWatermark[]? Apply(AuctionPostWatermark[]? current, AuctionPostWatermark[]? updates) =>
        updates is not { Length: > 0 } ? current : [.. (current ?? []).Concat(updates)
            .GroupBy(entry => entry.CharacterId).Select(rows => rows.MaxBy(row => row.PostedAt)!)];
}
