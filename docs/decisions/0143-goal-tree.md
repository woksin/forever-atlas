# ADR 0143: The goal tree is authored facts; progress and next steps are composed on read

**Status:** Accepted. Not yet verified by a build or a run.

## Context

Spec §11.16 asks for a goal tree and opportunity planning (B-210). The app already has gold goals (ADR 0034), collection targets with a Guide opportunity plan, reputation goals per character, profession records and cross-character holdings. Each lives in its own module, and nothing lets the player state one long-term aim ("epic mount on an alt") and break it into parts that those modules already observe.

## Decision

- A goal is what the player states: a name, a measure, owner characters (none means the whole workspace), an optional deadline, an optional parent and the goals it waits on.
- Five new events are appended to the **workspace** event source: `AccountGoalDefined`, `AccountGoalRenamed`, `AccountGoalLinked`, `AccountGoalCompletionMarked`, `AccountGoalArchived`. `GoalTree` reduces them, keyed by workspace, alongside `WorkspaceCreated` and `WorkspaceDeleted`. No existing event type changes.
- A measure never carries game data. It points at something the app already holds:
  - `Gold`: an existing gold goal, evaluated with `GoldGoalMath` so the two cannot disagree. The tree does not restate a copper target.
  - `Level`: `CharacterDirectoryEntry.Level`.
  - `Reputation`: `ReputationState` standing for a faction id. The form offers only observed factions (and the synthetic catalog beside demo data).
  - `ProfessionSkill`: `ProfessionState` (import or manual entry, whichever is in effect). The form offers only profession keys already seen.
  - `ItemsHeld`: available stock by the shared rule of ADR 0027, for the owners or the workspace.
  - `Collection`: an existing collection target and its acquired mark, which is itself a manual mark and is labelled so.
  - `Manual`: nothing is observed; only the player's mark completes it.
- Progress is not stored. `GoalTreeOverview.GoalTreeInWorkspace` composes the tree with those read models and re-evaluates every five minutes because deadlines and staleness move with the clock.
- State is one of `Unknown`, `Open`, `Reached`, `MarkedDone`. For the original observed measures, `Reached` means the measure is met; the checklist measure added in [ADR 0168](0168-goal-tree-gaps.md) can also reach without an observation. `MarkedDone` is the player's mark and is shown as such on any measure. A goal with several owners is reached when every owner is observed at the target; one owner observed below it keeps it open; otherwise a missing observation makes it unknown. An item count of zero with an unobserved bag or bank in scope is unknown; a positive count below the target is open and flagged as a lower bound.
- By default a parent does not complete from its sub-goals. Sub-goals are the player's breakdown, and the app cannot know the breakdown is complete. The page says when all sub-goals are done and leaves the parent to its own measure or mark. [ADR 0168](0168-goal-tree-gaps.md) adds an explicit checklist measure.
- Links are validated on write: a parent must exist and not be in the goal's own subtree, depth is at most 6, dependencies must exist and not form a cycle. Archiving removes the goal's subtree from the read model and drops dependencies on it.
- Next steps exist only for an open goal with no open sub-goal that waits on nothing. Each step is a kind, an optional character, item and observed shortfall, and the client maps the kind to an existing screen. Steps for items first name other characters' bags and bank stock (transfer), then the market item page and Workshop for what is still missing. The step never claims a price, a route, a recipe or a time.
- Nothing is automated in the game, and the Today hint only counts and names goals; it does not feed the advisor's scoring.

## Alternatives considered

- Extending `GoldGoalBook` to hold other goal kinds. Rejected: its events and pace math are specific to coin, and changing them would alter existing event types.
- Storing progress through a reactor on each observation. Rejected for the same reason as ADR 0034: progress depends on the clock and on several sources, and a stored value could disagree with the screens it links to.
- Rolling a parent's completion up from its children. Rejected, see above.

## Consequences

- A goal's measure, owners and deadline are fixed at definition. Changing them means archiving and defining again; an edit event can be added later without changing the five events.
- A gold or collection goal whose linked target is closed shows as unknown with a step to set it again.
- The overview reads the account snapshot and profession state on every change of a character in the workspace. That matches Raid prep readiness and is bounded by the 200-goal cap.
- `ReputationState` has no workspace key, so the query reads all of it once per evaluation and narrows by the workspace's characters, and a reputation change alone does not trigger a re-evaluation.
- Not done at the time: export/import of goals for workspace backup, Agenda deadlines, per-goal shopping needs computed from Workshop, name search for items, played time as a measure, specs.

## Addendum: read-only addon cache

[Addon Goals v1](../integrations/addon-goals-v1.md) exports open goals for one imported character plus workspace-wide goals. It samples the existing overview and shares its shortfall calculation rather than storing progress or duplicating how goals are evaluated. The Connector writes a bounded, character-matched cache for 24 hours; next steps are plain text. This handoff does not back up the tree, import changes, or execute game actions.

## Addendum: Agenda deadlines and alerts

- **Week** puts every dated account-tree or Ledger gold goal on its deadline's calendar day in the selected time zone, including goals whose progress is unknown or complete. Entries show the current state and a positive shortfall where known, with bounds for partial measurements. Gold shortfalls use coin denominations. Tree goals and standalone gold goals remain separate goals even when linked. The main Agenda timeline keeps its existing gold pace rows; [ADR 0168](0168-goal-tree-gaps.md) adds account-goal deadlines there too.
- **Browser notifications → Goal deadline alerts** stores a 1–365 day lead on the workspace stream (`goal-deadline-lead-set`); the default is 3 days and each day is 24 elapsed hours. The new preference uses a live read model removed on workspace deletion and is not included in the portable workspace export.
- An Open goal is eligible when its future deadline is in the lead window or when its deadline has passed. These conditions are checked even on the initial live read. Reached alerts use the existing `GoalReachedObserved` event, via `GoalReachedLog` and `GoalMilestonesInWorkspace`, rather than comparing progress snapshots. The recorder runs for the selected non-demo workspace throughout the app. It logs goals the first time Atlas sees them meet their target from observed progress. Goal completion marks, collection acquisition marks and manually entered profession ranks do not qualify. A new logged milestone is eligible only while the goal is still Reached; the initial milestone snapshot is history, not a batch of new alerts. No alert is eligible while the goal is Unknown; demo workspaces do not run alert sources.
- Use the existing Agenda category, [quiet hours and grouping](0134-notification-quiet-hours.md), and `/alerts`. The occurrence key is goal kind, goal ID and condition within that workspace/category, independent of the deadline date. In the same browser, a previously claimed 24-hour gold deadline alert counts as the approaching alert. Existing history rows and event schemas are unchanged. As with other browser alerts, desktop deduplication is across tabs of one browser profile; the server deduplicates records by identity. There is no background delivery or replay of already logged milestones. First seen can be later than when the goal actually reached its target.
