# ADR 0377: One raid night poll book per workspace

Status: Implemented (B-652). The page is not built yet.

## Context

Groups need to compare availability before choosing a raid night, without storing member names in history.

## Decision

- A client-chosen id identifies a poll of two to seven calendar dates. Workspace-sourced facts record proposals, answers, withdrawals and choices in one reduced book per workspace.
- A member has at most one answer per date. Choosing a date does not lock the poll; answers and the choice can still change.
- A workspace holds at most 50 polls. Removing one frees its place; its earlier facts stay in the event history until the workspace is erased.
- Only current members count toward availability. No answer is not a No. The recommendation returns every date tied for most Yes, then most Maybe, and recommends nothing if both totals are zero.
- Private backups preserve proposals, current answers and choices, not member labels. Restore detaches member ids from the local member list, so restored answers do not count toward current availability.

## Consequences

Concurrent edits may ask one writer to retry. Answers on polls without a chosen date protect members from automatic pruning, but members can always be forgotten explicitly.
