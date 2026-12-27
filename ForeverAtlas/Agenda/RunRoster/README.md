# Run roster

The owner-only Agenda panel keeps the current draft; the workspace query supplies upcoming and retained past sheets. After a successful command the panel refreshes the query. A `runDate` in the address opens the planning form with that date filled in, once. Instance and participant names are free text, not identifiers for game data.

The sheet disappears at the start of the UTC date that is the chosen number of days after the run date. After that, commands cannot edit or revive it. Like Lent and owed, the reducer prunes expired sheets on the workspace's next roster mutation; historical events remain in Chronicle until workspace erasure. Removing a sheet or slot removes it from the view, not from event history. Full local disaster-recovery backups can retain the Chronicle database.

Command audits omit all typed details. No roster data is registered for workspace exports, stored workspace backups, snapshot or print views, support bundles, or provider/MCP operations. The roster does not have a one-off export option. The one thing that can be copied is the text from **What the run still needs**: the run's name and date and how many are missing per role, never names or notes. The wanted numbers stay in the form.
