using System.Collections.Immutable;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>Projects rolling price state within the query scope, retaining no windows.</summary>
[Scoped]
public sealed class ScreenerPriceView
{
    readonly object _sync = new();
    IObservable<ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>>>? _prices;

    public IObservable<IEnumerable<ScreenerPrice>> Observe(MarketKey market, IReadModels models)
    {
        lock (_sync)
        {
            _prices ??= Connect(models).Replay(1).RefCount();
            return _prices.Select(prices => prices.GetValueOrDefault(market)).DistinctUntilChanged()
                .Select(prices => prices?.Values ?? Enumerable.Empty<ScreenerPrice>());
        }
    }

    static IObservable<ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>>> Connect(IReadModels models) =>
        Observable.Defer(() =>
        {
            var watcher = models.GetWatcherFor<ItemPrice>();
            // Chronicle renews readiness on reconnect. Re-seed to recover changes missed during the disconnect.
            return Observable.Timer(TimeSpan.Zero, TimeSpan.FromSeconds(1))
                .Select(_ => watcher.Subscribed).DistinctUntilChanged()
                .Select(ready => Observable.FromAsync(() => ready).SelectMany(_ => Build(models, watcher.Observable)))
                .Switch();
        }).Catch((Exception _) => Observable.Timer(TimeSpan.FromSeconds(1)).SelectMany(_ => Connect(models)));

    static IObservable<ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>>> Build(
        IReadModels models, IObservable<ReadModelChangeset<ItemPrice>> changes) =>
        Observable.Create<ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>>>(observer =>
        {
            var index = new PriceIndex();
            var sync = new object();
            var pending = new Dictionary<string, ScreenerPrice?>();
            var ready = false;
            var updates = changes.Select(change => (Key: change.ModelKey.Value, Price: change.ReadModel is { } price && !change.Removed
                ? ScreenerPrice.From(price) : null)).Buffer(TimeSpan.FromMilliseconds(100)).Where(batch => batch.Count > 0)
                .Subscribe(batch =>
                {
                    lock (sync)
                    {
                        foreach (var (key, price) in batch)
                        {
                            if (ready) index.Put(key, price);
                            else pending[key] = price;
                        }
                        if (ready) observer.OnNext(index.Prices);
                    }
                }, observer.OnError);
            var seed = Observable.FromAsync(async () => (await models.Current<ItemPrice>())
                .Select(price => (Key: price.Id.Value.ToString("D"), Price: ScreenerPrice.From(price))).ToArray())
                .Subscribe(initial =>
                {
                    lock (sync)
                    {
                        foreach (var (key, price) in initial) index.Put(key, price);
                        foreach (var (key, price) in pending) index.Put(key, price);
                        pending.Clear();
                        ready = true;
                        observer.OnNext(index.Prices);
                    }
                }, observer.OnError);
            return new CompositeDisposable(updates, seed);
        });

    sealed class PriceIndex
    {
        readonly Dictionary<string, MarketKey> _markets = new();
        public ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>> Prices { get; private set; } =
            ImmutableDictionary<MarketKey, ImmutableDictionary<string, ScreenerPrice>>.Empty;

        public void Put(string key, ScreenerPrice? price)
        {
            if (_markets.Remove(key, out var oldMarket) && oldMarket != price?.MarketKey)
            {
                var remaining = Prices[oldMarket].Remove(key);
                Prices = remaining.Count == 0 ? Prices.Remove(oldMarket) : Prices.SetItem(oldMarket, remaining);
            }
            if (price is null) return;
            _markets[key] = price.MarketKey;
            var market = Prices.GetValueOrDefault(price.MarketKey) ?? ImmutableDictionary<string, ScreenerPrice>.Empty;
            Prices = Prices.SetItem(price.MarketKey, market.SetItem(key, price));
        }
    }
}
