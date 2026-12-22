# ADR 0365: Private time capsules in Recap

Status: Implemented (B-631, #333); browser verification pending.

## Context

A player can write to their future self without the live UI fetching the note early. The target is one calendar date or one character and a level. Opening needs no write or background job.

## Decision

- `time-capsule-sealed` and `time-capsule-discarded` are workspace-stream events, owned via source. The book holds at most 100 capsules; a trimmed note has 1–1,000 characters and is not audited. Workspace erasure clears the book and its event history. Discard removes the current capsule, not its historical event or prior backups.
- A date opens at midnight in the browser time zone recorded at sealing (UTC fallback). A level opens on retained played-time observations at or above the target, falling back to the current observed roster level when played-time evidence does not establish it. Unknown levels do not open capsules. The list marks removed or retired characters and makes their notes readable.
- Today shows only that a capsule opened, for seven calendar days including the opening date or seven days from a level observation. Making a removed character's note readable is not a Today opening. Neither the indicator nor a sealed result carries note text.
- Only full private workspace downloads and stored backups include capsules. A restore remaps character IDs, preserving a readable removed-character capsule if the character was not exported. Restore doesn't apply future-target admission. Selective merge adds new capsule IDs without overwriting existing notes. Capsule notes do not feed copies, shares, addon exports, Advisor, MCP, support bundles or global search.
