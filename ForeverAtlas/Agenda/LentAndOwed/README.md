# Lent and owed

This owner-only Agenda panel owns the draft, close reason, and command feedback; the workspace query owns the visible log. An accepted command refreshes the query rather than patching a local copy. The return-by value is an ISO calendar date evaluated in UTC; age is elapsed whole days since the original record.

The log deliberately has no portable or stored workspace backup section and is not included in Agenda downloads, print views, or support bundles. Commands omit all terms from audit data; this is not encryption. Closed entries stop appearing, and stop accepting commands, 90 days after the close. The projection prunes them on the workspace's next log mutation; the original events (including private terms) remain in Chronicle until the existing workspace erasure path runs. Removing an entry removes it from the log, not from event history. Full local disaster-recovery backups contain the Chronicle database and may retain previously captured private terms.
