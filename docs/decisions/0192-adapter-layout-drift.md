# 0192 — Refuse drifted SavedVariables files

**Status:** Implemented for B-395; build, generated proxies, specs and runtime are unverified.

## Context

The compatibility center reports installed addons and file freshness, not whether a supported adapter can still read a file after an update. A changed field or version could previously leave good rows beside silently skipped rows. Neither an unreadable new file nor a missing section is evidence that the player's earlier observations should be removed.

## Decision

- Run a pinned-layout check in the same server readers used for confirmation, before producing observations. Report only fixed contract paths (wildcard dynamic keys), expected and actual types, and a category for an unsupported version or encoded shape, never values or version numbers from the file. Syntax and parser limit errors remain distinct; intentionally unsupported sections are not interpreted. Keep one adapter per upload. A known filename can identify a missing root; it never makes a reader accept a new root or pick a database in a mixed file.
- A drift check may only report structural mismatches that the corresponding reader would reject for the entire file. Keep the reader’s per-row skips and optional-section fallback behavior, including ignored versions of optional sections. Check the account and farm-session views of the Forever Atlas export against their own reader requirements.
- Preview surfaces the structure-only report in English and Norwegian Bokmål. Store at most 24 distinct differences for a reported adapter check. The compatibility center and B-386's shared Data-quality query display outstanding drift in the workspace and the last known successful import with its age. For adapters without a batch receipt, older imports made before tracking may have no known success timestamp. A successful later import supersedes the diagnostic; failed attempts do not alter earlier gameplay observations.
- Connector sync checks each configured file independently; a refused snapshot neither advances its successful cursor nor prevents the next file from being processed. `status` shows the retained structure-only refusal; connector `import --dry-run` diagnoses it without reporting an event. Diagnostic exports do not carry the refusal detail.
- Persist only the adapter ID and contract differences in `AdapterLayoutDriftDetected`. `PinnedAdapterImportAccepted` contains only an adapter ID for successful writes with no shared import-batch receipt. Use Chronicle occurrence times for age. Neither event is in workspace export. See the [event model](../architecture/event-model.md).

## Pinned layouts

Forever Atlas addon export v1; Alts Forever v1/v2; AltStable; Nova Instance Tracker; NovaWorldBuffs; BagSync generation 3; Syndicator v1/v2; DataStore module files; Journalator v1; Questie; RestedXP; AllTheThings; AutoBiographer; ItemRack; Outfitter v22; GatherMate2; LootAppraiser Reloaded; Auction House DataBase; and Auctioneer Classic Era (`Auc-ScanData`). Auctionator is unverified and the opt-in mapping is unchanged.
