# Recap

Period recap and weekly review for one workspace.

- `RecapPage.tsx` owns the filter state (mode, picked date, time zone) in React and composes the recap sections, `Scorecard/ScorecardPanel.tsx` and `WeeklyReview/WeeklyReviewPanel.tsx`.
- `recapBlocks.ts` and the `recap*.ts` modules are pure derivations over the read models; the views only render them.
- `WeeklyReview/Reflection/ReflectionPanel.tsx` keeps the typed draft synchronously in React state; the saved value comes from the read model.
- `WeeklyReview/Notifications` reads the most recent completed ISO week through the existing recap queries. The browser dispatcher owns delivery and deduplication; its click target opens Recap with `reviewWeek` as the initial picked date.
- Presentation uses Components controls and the colocated CSS files. The only remaining MUI control is the native date `TextField` in `RecapPage.tsx` (Components `TextInput` has no date type); the Scorecard tables are native semantic tables.
