# 0226 — Include farm sessions in portable workspace backups

Status: Implemented, unverified (B-015, B-317, B-412).

## Decision

- Add optional `farmSessions` to the workspace envelope, not to the v1 account snapshots or addon formats. Include only non-sample sessions owned by active workspace characters. Restore and merge resolve the owner by exported identity and warn rather than assigning a session to another character when its owner is missing, archived or linked away.
- Export a fixed set of journal fact kinds in append order and preserve each occurrence time. Replay those facts instead of saving the current yield: price-table valuations remain estimates, realized sale/cost/raw-gold facts stay separate, and purse movement retains its cause and gap flags. Fact payloads allow additive fields. Cross-feature links (Today and reputation goals) are not part of this section.
- Restore retains the portable session ID and writes to the native destination stream: reported sessions are keyed by source and source session key, and finished keyless manual sessions by the destination character and original start/end times. Only unfinished keyless sessions use a backup-specific stream derived from the portable ID. Restore and add-only merge skip both held portable IDs and occupied stream IDs, reading projected journals and the workspace-keyed `workspace-farm-session-indexed` event. The index also guards concurrent backup merges before their journals project and lets deletion find those streams. The new-workspace import retains its file-fingerprint guard.
- Cap the section at 1,000 sessions and 2,000 facts per session, within the workspace byte and event budgets. An oversized section is refused, not truncated.

## Verification outstanding

Build, specs and an end-to-end export, restore, merge and deletion rehearsal were not run on this track.
