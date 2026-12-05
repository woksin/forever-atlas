# ADR 0070: Forecasting reads prices through its own contract; content facts are fixture-only for now

**Status:** Accepted for M8.

## Context

M8 needed price history to forecast and backtest before the Market module (M2) was available. Content facts still need a source of real announcements; that is out of scope until M9 can propose them. Inventing prices or announcements and presenting them as real would break the spec's rule that unknown stays unknown.

## Decision

- `Forecasting/` owns `IPriceHistorySource` (`ListSeries`, `GetHistory(series, from, until)`). It has no reference to Market. Every history carries `IsFixture` and a `SourceLabel`, and the UI shows both.
- M8 shipped with `FixturePriceHistorySource` (synthetic, deterministic series). The standalone demo remains selectable after M2 integration.
- Content impact relations come from `IContentImpactCatalog`, also fixture-only today, with the same labelling.
- Content facts are fixture or manually proposed. A fact drives forecasts and plans only after human verification (`Confirmed` or `Rescheduled`). Tentative, rejected and cancelled facts never do.
- Forecasts are computed on read and not stored. Backtests are recorded as events, including failed runs.

## M2 integration

`MarketPriceHistorySource` reads `ItemPriceHistory`; it does not call providers. The host composes it with `FixturePriceHistorySource` and routes by the selected series key, not by the amount of data returned. Market keys in Forecasting include the canonical market scope, provider ID and fixture classification. The item key is `item:<numeric item ID>`; standalone demo keys are unchanged. Market's saved fixture observations and the generated forecast demo remain separately labelled.

The adapter uses retained minimum asks in observation order and within the inclusive requested window. Null asks remain null; a known series with no observations in the window stays empty. Unknown series return null.

## Consequences

The standalone fixture demonstrates the method on synthetic data and says nothing about real markets. Any real-data claim needs a fresh backtest against stored, non-fixture Market history.

The existing Market read model keeps at most 1,500 points per market item and has only one retained point per observation instant, even when providers overlap. Its points lack per-observation retrieval or revision history, so the cutoffs are chronological by observation time, not a reconstruction of data availability at a historical instant. Market series use no content flags until item IDs can be joined to verified facts in their market's scope.
