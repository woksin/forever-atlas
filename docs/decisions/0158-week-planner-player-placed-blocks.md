# 0158 — The week planner shows fixed items as they are and lets the player place the rest

## Status

Accepted. Not built, tested or run.

## Context

B-349 asks for one week across features: timers and cooldowns, goal deadlines, raid plans, expiring mail and farm or crafting blocks, with the reason for each placement. The Agenda week already lays the dated items over seven days of a chosen time zone. What was missing is the work that has no date: farm steps of a saved Today plan and saved Workshop plans.

The open question was whether the application should place those blocks itself or the player should.

## Decision

- **Fixed-date items stay as they are.** Timers, cooldowns, lockouts, mail expiry, reminders, regional resets, raid plans and goal deadlines keep their own instants and their own status wording. The planner does not move, merge or reinterpret them.
- **The player places plan steps; the application only suggests.** Play hours are not observed and a saved estimate is not a schedule, so an automatic layout would read as a promise. The planner offers things to place: farm and crafting steps of the latest saved Today plan that is not superseded, and saved Workshop plans that are not archived and have unchecked steps. Each is shown with why it is offered. Nothing is recorded until the player presses Place.
- **The suggested slot is deterministic and explained.** It is the shown day, today or later, with the least planned time, at the half-hour start nearest 19:00 that touches neither quiet hours nor another planned block. When no such start exists the text says so and the player chooses. 19:00 is a display default, not an observed habit. Workshop plans carry no time estimate, so their 30 minutes is stated as a placeholder.
- **Scheduled is not confirmed.** A block is labelled Planned, never done, ready or on track. Removing a block does not mean the activity happened. A Today step keeps its saved estimate and is flagged when the saved plan is past its validity time; nothing is rechecked against prices or game state.
- **Blocks are event-sourced and workspace-scoped**, like reminders: one event source per block, with `week-block-placed`, `week-block-moved` and `week-block-removed` (see `docs/architecture/event-model.md`). The plan is the player's authored state, so it follows the workspace across browsers and is not kept in browser storage.
- **A block is a local day and clock time, not an instant.** The player plans "Tuesday at 19:00" in their own time. Storing a date and a minute keeps that meaning, matches how quiet hours are stored (local minutes and a weekday mask), and avoids inventing an offset. The consequence: a block does not shift when the week's time zone field is changed, and the calendar export writes it as floating local time with `STATUS:TENTATIVE`.
- **Quiet hours are respected by marking and by suggestion.** A block that touches the workspace's quiet hours is marked, and suggestions avoid them. The player may still place a block there; quiet hours are a notification setting, not a prohibition. The planner sends no notifications, so there is nothing new to hold back.
- **Workspace export and import carry the blocks** as the optional `weekBlocks` section (ADR 0136 pattern): array cap of 5000 checked on export and import, each entry validated by `PlaceWeekBlockValidator` before anything is left out, duplicate ids refused, new ids derived per import, and blocks for a character the file does not identify left out with a counted warning. `SourceId` is not exported, because saved Today and Workshop plans are not in the file; the source stays as a label. The schema version stays 2: the section is optional, as with the earlier player-setting sections.

- **Placing needs an active workspace and a roster character.** `PlaceWeekBlock` reads `WorkspaceContents` and refuses a deleted or unknown workspace and a character that is not in the workspace roster, so every placed block can be exported and imported again. It also appends `workspace-week-block-indexed` to the workspace stream; deletion removes the indexed blocks as well as the projected ones. Import appends the same pair of events. Demo workspaces may hold blocks, as they may hold reminders.
- **The export cap is checked on the blocks that are written**, and import refuses a block without `startMinute` (an explicit 0 is midnight) or with an empty character id.

## Consequences

- A removed block stays in the workspace index; removing its stream again on deletion is harmless.
- Suggestions treat the part of the previous day's blocks that runs past midnight as taken.

- The Agenda week has one editable section; the rest remains read-only.
- A placed block does not follow its source: recomputing or archiving a Workshop plan, or superseding a Today plan, leaves the block as placed.
- An imported block from a saved plan no longer points at it, so that plan can be offered again in the new workspace.
- The quiet-hours overlap check is wall-clock arithmetic and does not model a daylight saving change inside a block.
- Blocks from past weeks are kept until removed and are exported; there is no pruning.
- The character filter hides blocks for other characters and blocks without a character, as it does for other entries.
- Today plan steps are titled with the saved activity key, as the saved plan page shows them, because saved plans do not retain display text.

## Not done

- No automatic layout from stated hours per day; there is no stated-hours setting yet.
- No notification for a planned block.
- No link from a planned block to a farm session or to checked Workshop steps.
