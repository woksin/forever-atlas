using System.Runtime.CompilerServices;
using ForeverAtlas.Content.Fixture;

namespace ForeverAtlas.Forecasting.Fixture;

/// <summary>
/// Synthetic hourly price series for explicitly exploring forecasts without stored Market history.
/// Each price is a pure function of the hour, so the series is stable between calls and never changes in hindsight.
/// It does not describe any real market.
/// </summary>
/// <param name="clock">Clock; the source never returns observations later than now.</param>
public class FixturePriceHistorySource(TimeProvider clock) : IPriceHistorySource
{
    public const string SourceLabel = "Fixture series (synthetic, not market data)";

    public static readonly ForecastSeriesKey Market = "fixture:market";

    const string MarketName = "Fixture market";

    static readonly FixtureSeries[] _series =
    [
        new(ContentFixture.HerbA.Key.Value, 1_800, 11, 0.04, 60, true),
        new(ContentFixture.PotionA.Key.Value, 42_000, 23, 0.04, 60, false),
        new(ContentFixture.OreB.Key.Value, 6_500, 37, 0.35, 60, false),
        new(ContentFixture.BarB.Key.Value, 15_000, 41, 0.04, 60, false),
        new(ContentFixture.ClothC.Key.Value, 900, 53, 0.04, 4, false),
        new("item:2589", 240, 61, 0.15, 365, false, "Linen Cloth"),
        new("item:2770", 870, 67, 0.12, 365, false, "Copper Ore"),
        new("item:2318", 650, 71, 0.10, 365, false, "Light Leather"),
        new("item:2447", 460, 73, 0.14, 365, false, "Peacebloom")
    ];

    /// <inheritdoc/>
    public Task<IReadOnlyList<PriceSeriesDescriptor>> ListSeries(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PriceSeriesDescriptor>>(
            [.. _series.Select(series => new PriceSeriesDescriptor(Market, MarketName, series.Item, NameOf(series), true))]);

    /// <inheritdoc/>
    public async IAsyncEnumerable<PriceSeriesDescriptor> BrowseSeries([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var series in await ListSeries(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return series;
        }
    }

    /// <inheritdoc/>
    public Task<PriceHistory?> GetHistory(PriceSeriesKey key, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken)
    {
        var series = key.Market == Market ? _series.FirstOrDefault(candidate => candidate.Item == key.Item.Value) : null;
        if (series is null)
        {
            return Task.FromResult<PriceHistory?>(null);
        }

        var now = clock.GetUtcNow();
        var end = until < now ? until : now;
        var retainedFrom = now.AddDays(-series.RetainedDays);
        var start = from > retainedFrom ? from : retainedFrom;
        var observations = new List<PriceObservation>();
        var lastHour = FloorHour(end);
        for (var hour = CeilingHour(start); hour <= lastHour; hour++)
        {
            observations.Add(new(ContentFixture.InstantOfHour(hour), series.PriceAt(hour)));
        }

        return Task.FromResult<PriceHistory?>(new(key, NameOf(series), observations, true, SourceLabel));
    }

    static string NameOf(FixtureSeries series) =>
        series.Name ?? ContentFixture.Names.FirstOrDefault(name => name.Key.Key.Value == series.Item).Value ?? series.Item;

    static long FloorHour(DateTimeOffset instant) => (long)Math.Floor(instant.ToUnixTimeSeconds() / 3600d);

    static long CeilingHour(DateTimeOffset instant) => (long)Math.Ceiling(instant.ToUnixTimeSeconds() / 3600d);

    sealed record FixtureSeries(string Item, double BaseCopper, int Seed, double MissingShare, int RetainedDays, bool ShiftsLevel, string? Name = null)
    {
        const int SlowKnotHours = 72;

        public long? PriceAt(long hour)
        {
            if ((Noise(Seed + 2, hour) + 1) / 2 < MissingShare)
            {
                return null;
            }

            var level = ShiftsLevel ? 1 + (0.3 * Noise(Seed + 1, hour / ContentFixture.ShiftPeriodHours)) : 1;
            var daily = 0.04 * Math.Sin(2 * Math.PI * hour / 24);
            var weekly = 0.06 * Math.Sin((2 * Math.PI * hour / 168) + Seed);
            var knot = Math.DivRem(hour, SlowKnotHours, out var offset);
            var blend = offset / (double)SlowKnotHours;
            var slow = 0.08 * ((Noise(Seed + 3, knot) * (1 - blend)) + (Noise(Seed + 3, knot + 1) * blend));
            var jitter = 0.03 * Noise(Seed, hour);
            return (long)Math.Round(BaseCopper * level * Math.Exp(daily + weekly + slow + jitter));
        }

        /// <summary>Deterministic value in [-1, 1) for a seed and an index (SplitMix64 finaliser).</summary>
        static double Noise(int seed, long index)
        {
            unchecked
            {
                var x = ((ulong)index * 0x9E3779B97F4A7C15UL) ^ ((ulong)seed * 0xD6E8FEB86659FD93UL);
                x ^= x >> 30;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 27;
                x *= 0x94D049BB133111EBUL;
                x ^= x >> 31;
                return ((x >> 11) / (double)(1UL << 53) * 2) - 1;
            }
        }
    }
}
