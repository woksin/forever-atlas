# ADR 0070: Forecasting reads prices through its own contract; content facts are fixture-only for now

**Status:** Accepted for M8.

## Context

M8 needs price history to forecast and backtest, but the Market module (M2) does not exist yet. Content facts need a source of real announcements, which is out of scope until M9 can propose them. Inventing prices or announcements and presenting them as real would break the spec's rule that unknown stays unknown.

## Decision

- `Forecasting/` owns `IPriceHistorySource` (`ListSeries`, `GetHistory(series, from, until)`). It has no reference to Market. Every history carries `IsFixture` and a `SourceLabel`, and the UI shows both.
- The only registered implementation is `FixturePriceHistorySource` (synthetic, deterministic series). Registration uses `TryAddSingleton`, so a later registration wins.
- Content impact relations come from `IContentImpactCatalog`, also fixture-only today, with the same labelling.
- Content facts are fixture or manually proposed. A fact drives forecasts and plans only after human verification (`Confirmed` or `Rescheduled`). Tentative, rejected and cancelled facts never do.
- Forecasts are computed on read and not stored. Backtests are recorded as events, including failed runs.

## Wiring Market later

Market adds an adapter class implementing `IPriceHistorySource` over its own price history, maps its item and market identifiers to `PriceItemKey` and `MarketKey` (the item key must equal the content subject key of kind item), returns null for unknown series and never returns observations after `until`, and registers it in its own module's service setup after Forecasting's. A null price means seen but unpriced. The fixture source can stay for demo workspaces. No Forecasting code changes are needed.

## Consequences

Forecasts and backtests today demonstrate the method on synthetic data and say nothing about real markets. Any real-data claim needs the Market adapter and a fresh backtest against it.
