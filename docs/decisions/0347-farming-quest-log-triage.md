# ADR 0347: Triage only observed quest-log evidence

Status: Source implemented; unverified (B-545).

## Context

The active quest journal records client quest IDs and titles, not the client-reported used slots, slot limit, zone headings, or quest levels. B-483 checks the client count while reading objectives but does not export the count. Its objective rows can also omit quests with no objectives. A row with every objective finished does not establish that the quest is ready to turn in.

## Decision

- Progression → Quests shows triage for the selected active character. Prefer that character's latest dated active log (including a confirmed alias when applicable); if none was observed, show the quest IDs present in B-483 objective readings without claiming the log is complete. Only matching readings from the same character stream are joined. Turn-in readiness uses an explicit B-437 client watch reading from at least as recently as the log used for the list. Quest level is unobserved; the displayed character level comes from the roster.
- Show slots, slot pressure, zone headings, and the zone turn-in hint as unobserved. Do not substitute a count of visible IDs, catalog levels, location, or routes. Until headings are observed, all entries are under one unobserved-zone heading; its copy action is private, localized plain text.
- Derive a bounded objective window per quest from the already-imported B-483 events. Compare the observed objective rows by objective number, preserving the start only while the rows match. A changed or missing objective set breaks that window. A late conflicting reading can shorten a window without replacing the latest rows. The seven-day default is adjustable for the current panel only; the threshold compares reading times rather than time elapsed since an import. Equal readings are not proof of what happened in between.
- The window is a replayable Chronicle read model, dropped on character removal. No event types, recent changes, undo entries, or history payloads are added. A workspace snapshot backup carries existing observations, not the derived window or the previous readings required to reconstruct its span. There is no addon change, catalog lookup, quest mutation, or tracking.

## Verification

A new demo includes a fictional objective read and uses its existing fictional readiness reading. One reading does not earn an unchanged flag. Build, Arc proxy generation and binding, Chronicle replay and erasure, browser behavior, and live-client behavior were not run on this track.
