# ADR 0001: Cratis and SQLite for a local-first companion

**Status:** Accepted for M0–M1. Where the source run keeps Chronicle's files is amended by [ADR 0361](0361-chronicle-data-in-a-named-volume.md).

## Context

Forever Atlas must work on a single machine without an external database server or a cloud account. The first milestone needs durable imports and replayable character state, not a production installer.

## Decision

Start from the Cratis Aspire C# template with SQLite. Use Arc for commands and queries, Chronicle for facts and stored read models, and Aspire to start the web application and Chronicle's development container. Persist SQLite files in the local `chronicle-data/` bind mount. Keep private snapshots and user data out of source control and build artifacts.

## Consequences

The development path requires Docker and is not a native desktop distribution. Verify SQLite persistence through a restart before claiming a complete local loop. Defer native kernel bundling until supported artifacts and licensing are verified. Do not add a required external database; later analytics will have a separate SQLite store, not a table in the operational event store.
