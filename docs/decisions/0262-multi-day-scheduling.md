# ADR 0262: Multi-goal, multi-day schedule proposal

**Status:** Accepted (implemented, unverified: no build, test or browser run)

B-213 (§12.6, §11.16) asks for a schedule that orders the work on several goals over several days. Atlas already holds the parts: the goal tree with dependencies and deadlines (ADR 0143), planned week blocks (`week-block-placed`, B-340), timers and lockouts, and the placeholder regional resets (B-016). What it did not hold is when the player can play. This ADR adds that one statement and a proposal computed from what exists.

## Decision

**One new event, for one new intent.** `play-windows-set` on the workspace stream holds the player's whole weekly availability: up to four windows per weekday, each a weekday (Sunday is 0, as quiet hours count days), a wall-clock start minute and a length of at least 15 minutes that ends the same day. Windows on one weekday may not overlap. An empty list clears the statement. Windows are the player's local clock time, never an instant, as week blocks are (they carry no time zone). `SetPlayWindows` states the whole week at once; `PlayWindowAvailability` is the reducer and is removed by `workspace-deleted`.

**The proposal is computed, not stored.** It is a pure function in the web client (`Agenda/Week/goalSchedule.ts`) over the goal tree, the play windows, the planned blocks, timers and resets that the Week page already reads. It adds no query, read model or stored proposal: a proposal that is stored goes stale the moment a goal, a block or a timer changes. The same input always gives the same output.

**Accepting reuses the week block.** The player adds one proposed block or all of them. Each becomes an ordinary `week-block-placed` with the new `Source` value `goal-schedule` and the account goal as `SourceId`. No event changed shape. After that it is a planned block like any other: movable, removable, in the calendar export. Nothing is placed without the player's click.

**Rules, in the order they apply.** The page states them next to the proposal, and each proposed block carries the rules that applied to it.

1. *What is scheduled:* every goal that is not reached or marked done and has no unfinished sub-goal. A goal with sub-goals finishes when they do, so it gets no time of its own.
2. *Dependencies:* a goal is considered only after every goal it waits on, and every goal a goal above it in the tree waits on. Waiting on a goal with sub-goals means waiting on its unfinished leaves.
3. *Order among the rest:* earliest deadline first. A goal also carries the deadline of any goal that needs it (its parent chain, or a goal waiting on it). Without a deadline: the order of the goal tree, then the goal id.
4. *Placement:* the earliest free time in the play windows of the shown days, at or after now, after the end of everything it waits on, and after its not-before evidence. A goal may be split across windows. Blocks start on a five-minute grid and are at least 5 and at most 720 minutes, the week block limits.
5. *One character online at a time:* proposed blocks never overlap each other or any planned block of the workspace, whatever character they belong to. A workspace is one player. Atlas does not model several game accounts played at once.
6. *Already planned:* minutes of a goal already in the plan as `goal-schedule` blocks that have not ended count against its duration, so adding a block and looking again does not propose it twice.

**Durations come only from existing data, else the player.** Two sources exist: the active farming time to target of a linked gold goal (B-342, the player's own farm sessions) and the block length the player gave a collection target (B-209). Every other goal shows "duration unknown" and is not scheduled until the player enters minutes. Entered minutes are page state, not an event: they are kept in the blocks the player adds, and a stored estimate per goal would be a second place for the same intent. A stored estimate can follow if players ask to keep one.

**Timers and lockouts.** A timer or lockout holds a goal back only when it belongs to the goal's character and its label names the goal, its subject or a next step. If its ready time is known, that is the not-before time. An observed raid lockout with no reset time (the timer list classifies it as unknown) uses the next weekly reset of the character's region, and the reason says that the reset schedule is a placeholder to verify in game. A matching manual timer with an unknown ready time is listed in the reason and not taken into account. Atlas holds no mapping from a goal to an instance, so a lockout with an unrelated label does not constrain anything; the planned-block overlap rule still applies.

**What it does not claim.** Not an optimum, not a prediction, not a promise about the game. A goal that ends after the deadline that ordered it is marked. A goal that does not fit says how many minutes are missing or why it was not placed: unknown duration, waiting on a goal that could not be fully placed, no free time, or a dependency loop.

## Relation to existing code

`Goals/Opportunities/Planning` already compares commitments day by day inside the opportunity planner (B-210). It is left as it is: it ranks opportunities, has no play windows and places no blocks. The new panel sits on `/agenda/week`, below the week plan it writes to, with a link to Goals.

## Workspace export, import, merge, deletion

- Export: optional `playWindows` array, absent when none are stated. The export version does not change; an older reader would refuse the unknown section as it does for other optional sections.
- Import: validated with the command's rule, at most 28 windows, appended as one `play-windows-set`.
- Merge: one guarded settings row compared against the `PlayWindowAvailability` model the merge command reads. Skip and keep-current leave the workspace's windows; take-incoming appends one `play-windows-set` that replaces the whole week with the file's.
- Deletion: the reducer drops the `PlayWindowAvailability` read model on `workspace-deleted`, so the windows leave the app, exports and merges. The `play-windows-set` events stay in the local Chronicle history, as for every other workspace event: deletion records a tombstone and removes read models, it does not erase or redact events (ADR 0188).
- Week blocks with source `goal-schedule` export and import through the existing week block section. As for the other sources, import does not keep `SourceId`, so an imported block no longer counts against its goal's duration.

## Events

| Event | Event source | Payload |
| --- | --- | --- |
| `PlayWindowsSet` (`play-windows-set`) | `WorkspaceId` | `Windows`: array of `Weekday` (0–6, Sunday 0), `StartMinute` (0–1439), `Minutes` (15 up to the end of the day). Empty clears. |

`week-block-placed` gained the `Source` value `goal-schedule`. Its payload is unchanged.

## Follow-up

- Specs for `SetPlayWindows`, the import section, the merge row and a table of cases for `proposeSchedule`.
- Regenerate the Arc proxies; `Agenda/PlayWindows/PlayWindow.ts` and `Agenda/PlayWindows/Setting/Setting.ts` are hand-written stand-ins.
- A stored duration per goal, and a mapping from goals to instances so lockouts constrain by identity and not by label.
