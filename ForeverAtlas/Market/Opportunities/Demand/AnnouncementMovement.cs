using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Opportunities.Features;

namespace ForeverAtlas.Market.Opportunities.Demand;

/// <summary>Bounded comparison of asking prices around publication, only for an independently evidenced item link.</summary>
internal static class AnnouncementMovement
{
    const int MinimumDaysPerSide = 3;
    static readonly TimeSpan _lookAround = TimeSpan.FromDays(7);

    internal static IReadOnlyList<DemandWindow> Attach(IEnumerable<DemandWindow> windows, IReadOnlyList<FeatureBook> series, DateTimeOffset asOf)
    {
        var build = series[^1].Observation.Evidence.GameBuild;
        return Array.AsReadOnly(windows.Where(window => window.EventGameBuild is null || string.Equals(build, GameBuild.Unknown.Value, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(build, window.EventGameBuild, StringComparison.OrdinalIgnoreCase))
            .Select(window => For(window, series, asOf)).ToArray());
    }

    static DemandWindow For(DemandWindow window, IReadOnlyList<FeatureBook> series, DateTimeOffset asOf)
    {
        if (window.PublishedAt is not { } published || published <= DateTimeOffset.UnixEpoch || published >= asOf) return window;

        var pricedDays = PricedDays(series, published, asOf);
        var before = pricedDays.Where(book => book.At < published).Select(book => book.Ask!.Value).ToArray();
        var after = pricedDays.Where(book => book.At > published).Select(book => book.Ask!.Value).ToArray();
        if (before.Length < MinimumDaysPerSide || after.Length < MinimumDaysPerSide) return window;

        var reference = Median(before);
        return window with
        {
            AskMovement = new(pricedDays[0].At.ToUniversalTime(), pricedDays[^1].At.ToUniversalTime(), before.Length, after.Length,
                Math.Round(100 * (Median(after) - reference) / reference, 2))
        };
    }

    static FeatureBook[] PricedDays(IReadOnlyList<FeatureBook> series, DateTimeOffset published, DateTimeOffset asOf)
    {
        var latest = series[^1];
        var coverage = latest.Observation.Coverage;
        if (coverage is not (BookCoverage.SummaryOnly or BookCoverage.Complete)) return [];

        var startsAt = published - _lookAround;
        var endsAt = asOf - published < _lookAround ? asOf : published + _lookAround;
        var publicationDay = published.UtcDateTime.Date;
        return series.Where(book => book.SameSeries(latest) && book.Observation.Coverage == coverage && book.Ask is > 0)
            .Where(book => book.At >= startsAt && book.At <= endsAt && book.At.UtcDateTime.Date != publicationDay)
            .GroupBy(book => book.At.UtcDateTime.Date).Select(day => day.Last()).ToArray();
    }

    static decimal Median(decimal[] sorted)
    {
        Array.Sort(sorted);
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
