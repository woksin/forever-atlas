# ADR 0365: Private time capsules in Recap

Status: Implemented (B-631, #333); browser verification pending.

## Context

A player can write to their future self without the live UI fetching the note early. The target is one calendar date or one character and a level. Opening needs no write or background job.

## Decision

- `time-capsule-sealed` and `time-capsule-discarded` are workspace-stream events, owned via source. The book holds at most 100 capsules; a trimmed note has 1–1,000 characters and is not audited. Workspace erasure clears the book and its event history. Discard removes the current capsule, not its historical event or prior backups.
- A date opens at midnight in the browser time zone recorded at sealing (UTC fallback, including for a restored zone this host does not know). A level opens on an observed roster level or retained played-time snapshot at or above the target. Confirmed links use the kept character and its aliases’ combined observations for reading and for the protected sealing decision. Archiving is reversible and does not open a capsule; subsequent observations still count. A missing roster row or workspace membership is not proof of removal. Only an explicitly missing character identity from a full restore makes the note readable as removed; workspace deletion clears the whole book.
- Today shows only that a capsule opened, for seven calendar days including the opening date or seven days from the earliest retained dated played-time snapshot at or above the target. Roster level without a dated snapshot opens the note in Recap but never shows the Today card. Later imports do not make that opening recent. Making a restored removed-character note readable is not a Today opening. Neither the indicator nor a sealed result carries note text.
- Only full private workspace downloads and stored backups include capsules. A restore remaps character IDs, preserving a readable removed-character capsule if the character was not exported. Restore doesn't apply future-target admission. Selective merge compares character IDs after placement, adds new capsule IDs without overwriting existing notes, and reports any capsules left out because their character is absent and not being imported. Capsule notes do not feed copies, shares, addon exports, Advisor, MCP, support bundles or global search.
