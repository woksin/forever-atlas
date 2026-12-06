# ADR 0349: A passive browser companion strip

**Status:** Implemented, unverified (B-551).

## Decision

Today opens `/companion` in a narrow browser window. `Connector open-strip` opens the paired workspace's loopback URL in the default browser, without starting a sync, making a Connector HTTP request or writing a file. The browser controls tab or window placement; the strip does not request always-on-top, access the game or load the app shell's notification delivery.

The strip reads existing queries. It takes the first three dated Agenda timers, reminders, mail expiries or trade windows in due order, leaving out stale or unknown evidence, and shows the active farm session's elapsed time net of pauses (held at the pause time if paused). It reads the selected workspace's quiet hours, shows their status silently and uses the shared theme and accessibility settings. Time, age and countdown labels update locally. Item-only search opens the existing Market item view separately, leaving the strip in place.

Pinning is an existing watchlist operation: add the literal `strip` tag (case-insensitive) in Market → Watchlist groups. Up to three tagged items in the selected market are shown, newest watch entries first. Each shows the latest dated minimum ask with its source and age, or no observed ask. Fixture prices can only be shown in the demo fixture market and are labelled. No pin event, backup format, erasure path, undo path or addon payload is added.
