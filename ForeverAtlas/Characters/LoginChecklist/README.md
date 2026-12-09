# Character login checklist

The character hub renders the checklist expanded. Today renders it on demand for the selected character, sharing the advice already read by the page. The checklist does not change game data or track completion.

`LoginChecklist` owns the live Agenda and bag-capacity reads. `loginChecklistRows` selects and labels rows. Agenda supplies timers (including profession cooldowns), open reminders, observed mail expiries and equipment below the configured repair threshold. Capacity comes from the character's observed bag slots, not from counting item stacks. Today picks link to their evidence drawer and use the oldest dated input, not the time the advice was computed.

Mail uses Agenda's 24-hour warning window, and near-full means five or fewer observed free bag slots, excluding the keyring. Undated evidence has unknown age; missing or incomplete capacity cannot establish a free count. Evidence older than seven days is marked stale. Mail also keeps Agenda’s earlier snapshot warnings. Follow each row’s link for the underlying evidence and controls.
