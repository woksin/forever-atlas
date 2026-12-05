# ADR 0117: Import Altoholic Forever inventory from separate DataStore files

**Status:** Accepted for source implementation; package and live-client compatibility not yet verified.

## Context

Altoholic_Forever `873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d` (1.60.005, interface 16001) declares only UI settings in its own SavedVariables. Its release workflow bundles AddonFactory and fourteen DataStore repositories from their default branches without locking revisions. The [source-pin and writer-layout table](../integrations/datastore.md) records all inspected commits and coverage. Each addon has an All Rights Reserved notice; we use the sources only to verify format facts, and copy no code or data.

The November blank-realm hotfix can leave two active `DataStore_CharacterIDs` records for one player. Their numeric IDs still refer to different module rows. Neither a realm string nor a same-name match is enough to decide which to import.

## Decision

- Require `DataStore.lua` and one or more of the verified inventory, character, mail, auction or currency module files. Validate literal data and the numeric identity join within bounded inputs. Preview every active record and its coverage; require explicit one-to-one mapping to existing workspace characters. Do not join duplicate records or create characters from the files.
- Emit the existing `InventorySectionObserved`, `AuctionListingsObserved` and `CurrencyObserved` events with `Source = "datastore"`. The exact batch is identified by workspace, sorted file hashes and sorted confirmed mappings. No schema or projection changes are needed.
- Read carried bags, character bank, normal item mail attachments, own listings, copper and ID-keyed currency totals. Preserve partial, undated provenance: module timestamps are not sufficient to date an entire emitted section. In particular the last auction scan replaces only one zone at a time, and a mailbox may include predicted attachments and lacks COD. Do not infer expiry, availability, sales or price history. Use the existing Syndicator/BagSync merge, never adding overlapping sources together or replacing a dated observation with an undated one.
- Defer crafts, reputations and quests: packed or indexed progression and differing freshness and provenance do not map directly to the existing canonical sections without more verification. Leave all other DataStore modules out of the import.

## Consequences

Import is manual and depends on selecting files from the same game account and save; matching numeric IDs cannot independently prove that the files came from that account. The upload limit can exclude unusually large files, and the layout is distinguished by writer structure rather than an on-disk version marker. Scope is the inspected Forever layout only. Verify with a real released package and Fresh/blank-realm Forever saves before claiming shipped compatibility.
