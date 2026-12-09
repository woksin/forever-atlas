using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Cooldowns.Idle;

internal sealed class IdleCooldownValues(IReadModels models, IItemPriceLookup? prices, IVendorPriceLookup vendorPrices)
{
    internal static IReadOnlyDictionary<TimerId, CraftOutput> MatchOutputs(
        IEnumerable<AgendaTimer> timers, IEnumerable<KnownRecipeObservation> observations)
    {
        var recipes = observations.ToLookup(row => (row.CharacterId, Group: ObservedRecipeIdentity.CooldownGroup(
            ObservedRecipeIdentity.CatalogId(row.ProfessionKey, row.Recipe))));
        return timers.Select(timer => (timer.Id, Matches: recipes[(timer.CharacterId, timer.SharedGroup ?? string.Empty)]))
            .Where(row => row.Matches.Count() == 1)
            .Select(row => (row.Id, Observation: row.Matches.Single()))
            .Where(row => row.Observation.Recipe.OutputItemId is > 0 && (row.Observation.Recipe.MinMade is > 0 || row.Observation.Recipe.MaxMade is > 0))
            .ToDictionary(row => row.Id, row => new CraftOutput(row.Observation.Recipe.OutputItemId!.Value,
                row.Observation.Recipe.MinMade, row.Observation.Recipe.MaxMade, row.Observation.ObservedAt));
    }

    internal async Task<IReadOnlyDictionary<TimerId, IdleCraftValue>> Load(
        WorkspaceId workspaceId, MarketKey? marketKey, IReadOnlyDictionary<TimerId, CraftOutput> outputs, DateTimeOffset now)
    {
        if (outputs.Count == 0)
        {
            return new Dictionary<TimerId, IdleCraftValue>();
        }

        var ids = outputs.Values.Select(output => output.ItemId).Distinct().ToArray();
        var references = await ReadReferences(workspaceId, marketKey, ids, now);
        var floors = await vendorPrices.GetQuotes(workspaceId, ids.Where(id => !references.ContainsKey(id)));
        return outputs.Select(row => (row.Key, Value: ValueOf(row.Value, references, floors, now)))
            .Where(row => row.Value is not null).ToDictionary(row => row.Key, row => row.Value!);
    }

    async Task<Dictionary<int, OutputPrice>> ReadReferences(WorkspaceId workspace, MarketKey? key, int[] ids, DateTimeOffset now)
    {
        var references = new Dictionary<int, OutputPrice>();
        if (prices is null || key is null || string.IsNullOrWhiteSpace(key.Value))
        {
            return references;
        }

        var quotes = await prices.GetQuotes(key.Value, ids, workspace);
        foreach (var quote in quotes.Values.Where(quote => !quote.IsFixture && quote.ReferenceCopper is > 0 && quote.ObservedAt <= now))
        {
            var count = await SampleCount(MarketItemId.For(key, quote.ItemId).Value, quote);
            references.Add(quote.ItemId, new(quote.ReferenceCopper!.Value, quote.Source, quote.ObservedAt!.Value, true, count) { HistoryDepth = quote.HistoryDepth });
        }

        return references;
    }

    // The price selection remains with IItemPriceLookup. Only attach a count when the matching evidence is still current.
    Task<int?> SampleCount(Guid id, ItemPriceQuote quote) => quote.ReferenceBasis is null
        ? LegacySampleCount(id, quote) : PreferredSampleCount(id, quote);

    async Task<int?> LegacySampleCount(Guid id, ItemPriceQuote quote)
    {
        var price = await models.GetInstanceById<ItemPrice>(id);
        return price is { IsFixture: false } && price.ProviderId.Value == quote.Source &&
            price.ObservedAt == quote.ObservedAt && price.ReferenceCopper == quote.ReferenceCopper ? price.SampleCount : null;
    }

    async Task<int?> PreferredSampleCount(Guid id, ItemPriceQuote quote)
    {
        var observations = await models.GetInstanceById<ItemSourceObservations>(id);
        return observations?.Sources.FirstOrDefault(source => !source.IsFixture && source.ProviderId.Value == quote.Source &&
            source.ObservedAt == quote.ObservedAt && source.LatestReference() == quote.ReferenceCopper)?.Window.Count(point => point.MedianCopper.HasValue);
    }

    static IdleCraftValue? ValueOf(CraftOutput output, IReadOnlyDictionary<int, OutputPrice> references,
        IReadOnlyDictionary<int, VendorFloorQuote> floors, DateTimeOffset now)
    {
        var price = references.GetValueOrDefault(output.ItemId);
        if (price is null && floors.GetValueOrDefault(output.ItemId) is { IsFixture: false, ObservedAt: { } observedAt } floor && observedAt <= now)
        {
            price = new(floor.UnitCopper, floor.Source, observedAt, false, null);
        }

        if (price is null) return null;
        var minimum = Total(price.UnitCopper, output.Minimum);
        var maximum = Total(price.UnitCopper, output.Maximum);
        return minimum is null && maximum is null ? null : new(minimum, maximum, price.Source, price.ObservedAt, price.IsAuction, price.SampleCount) { HistoryDepth = price.HistoryDepth };
    }

    static long? Total(long unit, int? quantity) => quantity is > 0 && unit >= 0 && unit <= VendorFloorQuote.MaxSafeCopper / quantity.Value
        ? unit * quantity.Value : null;

    sealed record OutputPrice(long UnitCopper, string Source, DateTimeOffset ObservedAt, bool IsAuction, int? SampleCount)
    {
        internal PriceHistoryDepth? HistoryDepth { get; init; }
    }
}

internal sealed record CraftOutput(int ItemId, int? Minimum, int? Maximum, DateTimeOffset ObservedAt);
