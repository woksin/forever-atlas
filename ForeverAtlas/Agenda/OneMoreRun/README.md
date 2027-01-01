# One more run?

`OneMoreRunPage` keeps the draft in the page and gets the current local minute from `useNow`. It needs no workspace and makes no requests or saves. The example times are invented. Atlas supplies no typical times.

`oneMoreRun.ts` reads the entire list before giving a plan, since skipping an unreadable run would change the verdict. It uses the clock and whole minutes, not dates or daylight saving changes. If the stop time matches the current minute, there is no time left. After that minute, the next occurrence is tomorrow.

The break counts before each run. The latest start times refer to the actual starts of the runs, not the start of the break. The typical run is the median, rounded up if needed.
