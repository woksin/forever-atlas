# ADR 0324: Explain import conflicts without changing the automatic merge

- **Status:** Implemented, unverified
- **Scope:** B-529, Data-quality inbox, import diff, and character section sources

## Decision

B-371 compares two files from the same source. The conflict view instead compares the incoming observation with the observation the automatic merge held immediately before it, regardless of source. Reuse B-371's own-workspace batch lookup and character stream index. Read only the selected import's character streams in append order up to its closing index; legacy unindexed imports use roster batch membership. Report on the stream the data was routed to, not a synthetic winner across linked characters. This is a read-time reconstruction, not a stored audit fact or a statement about current data.

Use the existing replacement rules without changing them. Compare reported whole sections: gold, bags, bank, mail items, equipment, professions, own auction listings, mailbox expiries and world buffs. Do not treat unknown as empty, a different partial report as a confirmed removal, or stack order as a difference. Do not claim a whole-section winner for quest progress, other per-record merge domains, or domains not in this comparison. A conflict needs two observations from different batches with retained batch provenance. No section values are combined or modified by this view.

Show both section observation times, export times, server receipt times, export generations and sources. A timestamp later than server receipt is a possible clock error, not proof; it does not reorder, reject or correct an import. Generation is export metadata, not a cross-device sequence. For native SavedVariables keys that carry a device label, show a workspace-specific short hash of the reported device, not the raw identifier; this is not connector authentication. Show unknown where evidence was not retained. Native exports from two devices normally have the same section source.

## Explicit choice and lifecycle

Offer a link to the existing character source comparison only where the alternative is a distinct, still usable source. Reuse the existing pin for gold, professions, bags and bank. It follows that source's latest usable observation, not a specific historical snapshot, export generation or device. If both files used the same source, or the other value was not retained as a pin candidate, the conflict is informational. Allowing exact historical pinning would change how current observations are stored and selected; do not introduce it here.

Record effective source pin/clear changes in Recent changes (kinds 104/105). Undo on the character stream restores the earlier pin or returns to automatic selection, using the existing `SectionSourcePreferenceSet` event. New live pin commands provide optional prior-pin metadata (including explicit unpinned state), so a new change does not need a historical journal rebuild to restore a pre-upgrade pin. Old and backup events can omit this metadata; when replayed they use the journal’s accumulated state. The event is already owned by the character for erasure and pins are already included in workspace backup/export and restored on import. No new events or bespoke HTTP/page routes. Arc exposes `ImportConflictsForBatch` through the existing query surface.

## Verification still needed

Verify generated Arc contracts, the indexed and legacy history paths, equal-time and older imports, future-dated exports without any disagreement, missing/partial sections, workspace isolation, linked characters and pin/clear/undo including replay and backup round-trips. Verify a first pin/clear after upgrading from a workspace that already had a pin, and verify journal replay if old pin changes are to appear in Recent changes. The scoped reader pages history on demand; large character streams and older unindexed imports need a performance check. No build, specs or runtime checks were run in this track.
