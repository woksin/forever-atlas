# ADR 0134 — Notification quiet hours and grouping

**Status:** Accepted

## Context

B-105 calls for reducing desktop notification noise without losing individual alerts. Browser permission, opt-in and category switches are local to a browser. Alert history is event-sourced and already deduplicated by workspace, category and occurrence.

## Decision

- Store quiet hours and grouping on the workspace event stream, with a live read model removed on `WorkspaceDeleted`. The optional trailing `notificationDelivery` section in `WorkspaceExport` exports the policy only. It is not a per-character `ExportedSections` field, and workspace import does not restore it. Browser permission, opt-in, history and pending summary counts are not exported.
- Quiet hours default to off (22:00–07:00, every starting day). The policy uses the device's local wall clock. The selected day is the day the range starts, including when the end is on the next date. The start is inclusive; the end is exclusive. Invalid or empty enabled ranges are refused. Agenda's zoned date helper locates the local calendar day; boundaries are constructed on their calendar dates instead of adding elapsed hours. Native local-time conversion chooses the earlier occurrence when a time repeats and advances a nonexistent boundary by the DST gap.
- Record each claimed alert in Alert history during quiet hours without firing a desktop notification. Keep only counts by workspace and category for the deferred summary in the existing browser deduplication database. One tab atomically takes those counts once the active workspace is outside quiet hours, then offers a single summary linking to Alert history. Check when settings change, when the tab gains focus and at 30-second intervals. Disabled categories do not contribute to the summary.
- Grouping defaults to on. Coalesce arrivals over 250 ms and send one OS notification per category with more than three newly claimed alerts. Grouped Agenda notifications open Agenda; grouped Market and Undercut notifications open the corresponding filtered Alert history. Each original alert still has its own history entry.

## Consequences

Delivery remains best-effort and local to open app tabs. The summary can wait until the app is open in that workspace outside quiet hours; closing the browser does not send alerts or recover candidates that were never observed. Pending counts are local browser data and are not a server delivery queue. Demos never send desktop notifications. Browser/API verification and generated proxies are pending.
