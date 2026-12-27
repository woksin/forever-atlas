# Pick a night

`NightPickerScreen` reads `ForNightPicker` and rereads it after every successful command; it keeps no copy of the polls. Each `RaidNightPollCard` owns choosing and removing. `AnswerGrid` sends one answer at a time through a queue, so the grid is never disabled and keyboard focus stays in place. `ProposeNightsForm` owns the draft dates and the client-chosen poll id.

The best night and the counts come from the server. `nightSentences.ts` only words them, and formats dates as UTC so the calendar day never shifts.

"Plan this run" opens the run roster on the Agenda Events page with `runDate` in the address. The roster fills in the date once and removes it from the address. "Start a supply drive" sends the same parameter to the new-drive form, which starts nothing by itself.
