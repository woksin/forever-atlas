# ADR 0229: Chart text alternatives (B-455) and alt quest overlap (B-450)

**Status:** implemented, not built, linted, tested or run.

## Chart text alternatives (B-455)

Decision: one shared component, `Design/ChartAlternative`, plus `summarizeSeries`, wraps every chart in the app (market price history, forecast band, inflation index). It adds an always visible text summary, a "Show as table" toggle for the drawn points (latest 200 rows, with a stated count) and a group label. Existing SVG drawing, ranges, markers and gap handling are unchanged.

- A trend is only described from three valued points; fewer gives "too few points" with the latest value, none gives "no data". Missing values are never counted as zero.
- Direction compares the first and latest valued points; below 2% it reads as unchanged.
- The inflation index and forecast panels already had tables of the same days; the toggle table is the drawn points only.
- Fixed `minWidth` on selects of the touched pages became `sm` and up, with full width below. Other pages were not audited; the manual checklist is in `docs/design/accessibility.md`. No automated zoom check yet (B-027).

## Alt quest overlap (B-450)

Decision: a read-only live query, `AltQuestOverlapInWorkspace`, built from the existing `CharacterDirectoryEntry` and `QuestJournal` read models. It lists quest ids that appear in the active log of two or more own characters of the workspace (retired, archived and linked aliases excluded), with per-character state (in progress, completed in log, not in log, not observed), level and the age of the log reading. A character without a usable observation is "not observed", never "does not have it". Shown in Progression → Shared quests.

- No new events and no quest database. Names are only those in `ActiveNames` as the client reported them; otherwise the screen says the name was not reported.
- The client reports no zone. Zone comes from the existing fixture catalog entry when it has the quest and is otherwise "Zone unknown"; groups sort known zones first.
- Matching is by quest id only, not by exact title.
- Only the active log counts toward "carried"; a quest that is only in completed lists on two characters is not an overlap.
