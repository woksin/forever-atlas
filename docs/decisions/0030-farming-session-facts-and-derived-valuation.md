# ADR 0030: Farm sessions store facts; value and rates are derived on read

**Status:** Accepted for M4. Not yet verified by a build or a run (see `docs/STATUS.md`).

## Context

Spec §12.1 requires actual, inferred and estimated money to stay apart, and §11.10 requires realized and provisional session value, repricing, pause handling and source deduplication. A stored "session value" would mix a fact (loot quantities) with an assumption (a price) and could not be repriced without rewriting history.

## Decision

- A session is one event source (`FarmSessionId`). Events carry facts only: loot quantities, raw gold, costs, sales with net proceeds, notes, pause and resume. Session start, end and pause instants are the events' occurred times, so a later import can set them to the reported times.
- Valuation is a recorded decision: `FarmSessionEnded` and `FarmSessionLootRepriced` carry the unit prices used and the price table version. The valuation at end is kept beside the latest one.
- The `FarmSession` reducer stores facts. `FarmSessionMath` derives realized net (raw gold + sales − costs), the provisional estimate of unsold loot, and rates when the session is read.
- Realized and provisional are separate fields end to end. An item without a price is `Unknown` and counted as unpriced; it is never valued at zero. A market reference outranks the vendor price.
- Gold per hour uses active time (window minus paused and reported inactive time), exists only for ended sessions of at least one active minute, and is otherwise null.
- Prices come from a synthetic table inside the Farming module (`ReferencePriceTable`), labelled as such in the API and the UI. The Market track will replace the lookup; the events already name their price source.
- Deduplication: a session reported by a source has an identity derived from workspace, source and source key. `LogFarmSession` derives the key from character, start and end.

## Consequences

Repricing never changes realized figures or history. Sums run on the server in `long` copper; per-entry bounds keep totals inside 64 bits. Sessions are read through `IReadModels.Observe` and mapped in process, which does not page: acceptable for a personal journal, to be revisited with thousands of sessions. A live session's pause time is measured between event times, so it depends on the server clock at append.
