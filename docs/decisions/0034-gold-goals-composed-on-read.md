# ADR 0034: Gold goals are stated facts; progress is composed on read

**Status:** Accepted. Not yet verified by a build or a run.

## Context

The spec asks for user-selectable goals (§22) and "observed liquid gold (not sum of unknown assets)" (§11.2). Imports already observe each character's coin, and the ledger already holds realized cash flows. Nothing connected the two to a target the player cares about, such as an amount of gold by a date.

## Decision

- A gold goal is what the player states: a name, a target in copper, a scope (all characters of the workspace or one), an optional deadline, a pace window of 1 to 90 days and an optional daily play time. No game value is assumed; the input bound on the target is a sanity limit, not a gold cap.
- `GoldGoalSet` and `GoldGoalClosed` are appended to the **workspace** event source. `GoldGoalBook` reduces them, keyed by workspace, alongside `WorkspaceCreated` and `WorkspaceDeleted`. Setting a goal with an existing goal identity revises it.
- Progress is not stored. `GoldGoalOverview.GoldGoalsInWorkspace` composes the book with `CharacterDirectoryEntry` (observed coin) and the counted, non-sample lines of `LedgerMath.Lines`, and re-evaluates every five minutes because the window and deadline move with the clock.
- Observed gold is the sum of the last observed coin in scope. A character without an observation adds nothing and is counted, so the sum is a labelled lower bound; with no observation at all the goal is `Unknown`, never zero.
- Pace is the realized ledger net inside the window divided by the window's days. No counted cash flow in the window means the pace is unknown, not zero. A non-positive pace projects no date.
- With a deadline, the needed gold per day is the remainder over the days left, and per hour when a daily play time is given. A goal is on track when the date projected from the recorded pace is on or before the deadline. Agenda and its week view compose deadlines from those same goal results, without creating reminder events.
- `CharacterGoldHistory` reduces existing `CurrencyObserved` events on the **character** event source. It keeps the latest observed value per UTC day, with at most 30 points per character. It uses the timestamp in the currency event, not the import time. This history is for display only; it does not determine pace.
- The alternative farm estimate uses the median realized copper per hour of ended, non-sample sessions in the goal's scope and window. It estimates active hours when both the median and the remaining amount are positive. It is not added to ledger pace or used to decide deadline status.
- Today modestly increases the gold score for eligible, positive-return activities in scope of a future goal that is behind. The bonus scales with the advisor's existing gold weight, does not stack across goals, and is withheld if any character in scope has unobserved gold.

## Consequences

- The pace knows only what the ledger holds. Gold earned and never recorded does not raise it, so a goal can be reached while the pace says otherwise. Observed gold decides `Reached`.
- A character-scoped goal counts only ledger lines of that character; lines with no character count toward workspace goals only.
- Not done: a pace calculated from successive gold observations, browser notifications for deadlines, and goals for items or currencies other than coin.
