# ADR 0336: Use an observed realm clock for local time conversion

B-542 · Implemented, unverified

## Observation

The addon already reads `GetServerTime()` as epoch seconds, but an epoch alone cannot tell us the realm's wall-clock time zone. Addon 0.2.16 pairs an epoch with the wall-clock minute from `GetGameTime()` and the client-reported realm name. The read-only scan runs when entering the world, at login and on manual export. It skips unavailable or secret values, and discards a sample if the epoch crosses a minute boundary during the read. It does not fall back to PC time. The optional `realmClock` section is version 1; the account export and SavedVariables root remain version 1.

`RealmClockObserved` is import evidence on the character stream. Its workspace ownership is indexed for erasure. The read model retains the latest reading per character and the query exposes the freshest per region and realm. Private backups carry that observation in the character snapshot. New demo loads seed a fictional realm clock; no demo rows are backfilled.

## Display and conversion

The header links to Agenda, where the player can choose from observed realms in the selected workspace. Both show the last reading's age. Since the realm time has no date, the local comparison shows the shortest signed difference around a 24-hour clock. The estimate uses the sampled realm-to-UTC offset; there is no inferred IANA realm zone. Pasting a 24-hour time such as `20:00 server` returns its next occurrence, within 24 hours, only if the offset was observed. The browser formats the resulting instant in its time zone and warns if its local offset changes between now and then. The realm offset itself can change independently; take a fresh reading before relying on an old estimate. The converter makes no server calls for input and does not store user text or emit user-edit events.

Regional daily and weekly resets are separate from the realm offset. Agenda formats the existing B-016/B-105 UTC instants in the browser's time zone, using the existing named-zone recurrence rules and preserving the fixture warnings. Build, generated proxies, browser behavior, live Forever APIs and actual reset schedules are unverified.
