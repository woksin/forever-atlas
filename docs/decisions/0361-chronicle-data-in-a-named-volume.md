# ADR 0361: Keep the source run's Chronicle data in a named volume

Status: Accepted (issue 310). Amends [ADR 0001](0001-cratis-sqlite-local-first.md) and [ADR 0188](0188-read-only-storage-overview.md); extends [ADR 0004](0004-live-queries-via-chronicle-readmodels.md).

## Context

The source run mounted `chronicle-data/` from the host into the Chronicle container, and the backend on the host opened the same SQLite read-model file. A SQLite database shared between a container and its host is corrupted under concurrent use, which loses data.

## Decision

- Chronicle stays on SQLite, in a Docker named volume that only its container opens. The volume name is stable for a checkout.
- The backend reads every Chronicle read model through Chronicle's API. It has no Entity Framework context over Chronicle's tables. This applies to the bundle too, so there is one read path.
- `chronicle-data/` keeps the application's own files. `Storage:ChronicleDatabasePath` still places them, although no Chronicle database is there.
- `Storage:ChronicleFilesLocal=false` tells the storage overview not to read Chronicle files.
- An earlier `chronicle-data/chronicle.db` stops startup and writes instructions beside it until the user records a choice. Atlas never moves, changes or deletes it.

## Rejected

- PostgreSQL for all Chronicle storage: adds a server and a second engine to test, no data move from SQLite was found, and ADR 0001 rules out a required external database.
- Events on SQLite with read models in PostgreSQL: the same backend cost, with two engines.
- Running the backend in a container: already rejected in [ADR 0258](0258-loopback-hardening-and-support-bundle.md).
- Only documenting the limitation: the fault loses data.

## Consequences

The source run cannot show Chronicle file sizes or event counts. Reads filter in memory, so large workspaces use more memory than the earlier database queries. The volume name includes a hash of the checkout path, so moving the checkout starts with a new volume. Removing the volume removes the data, including through `docker volume prune -a`.
