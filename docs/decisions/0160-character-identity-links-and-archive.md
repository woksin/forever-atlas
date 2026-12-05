# ADR 0160 — Character identity links and archive

**Status:** Accepted for B-348. Not built, tested or run on this track.

## Context

A character's workspace identity is derived: `CharacterId.For(workspace, account alias, source character key)` ([ADR 0003](0003-import-idempotency-and-section-merge.md)). The source key carries the name and realm, so a rename, realm transfer or faction change arrives as a new roster entry. The old entry keeps the history, goals, pins and ledger lines and goes stale; the new one starts empty. Gold is counted on both until the old entry ages out, and alts that are no longer played stay on the roster and in Today.

## Decision

### Links are confirmed, never inferred

`LinkCharacterIdentities(workspace, kept, alias)` is the only way two entries become one. The **kept** entry stays on the roster with everything recorded for it. The **alias** leaves the roster. The command appends `CharacterIdentitiesLinked` on the workspace and `CharacterIdentityAbsorbed` on the alias.

One step must resolve every identity, so the command refuses a link whose alias is already linked, whose kept entry is itself an alias, or whose alias has other entries linked to it. A kept entry can take more aliases: a third name after a second rename is linked to the same kept entry, from a suggestion or by choosing the two entries by hand in the review panel.

`UnlinkCharacterIdentities` undoes a link (`CharacterIdentitiesUnlinked` on the workspace, `CharacterIdentityReleased` on the alias). The alias is back on the roster with what was observed for it before the link.

### Imports route by the link, once per batch

`WorkspaceContents` holds the confirmed links as `IdentityRoutes`. `ImportAccountExport` already reads that read model for its decision; it now passes a resolver to `ImportTranslation.Translate`, which records every event of a linked alias on the kept character's stream. The `CharacterObserved` payload is unchanged: it still names the account alias and source key that were observed.

Auction mail is the exception to the stream choice. Each mail is its own event source, and its id stays derived from the character the export names, not the routed one. A mail first seen before a link and seen again after it is therefore one stream and is counted once in the ledger and statement. Its payload names the routed character, so new mail is attributed to the kept character.

Idempotency is unchanged. A batch is recorded once, keyed by `ImportBatchId`; the link in force at that moment decides the stream. Importing the same file again records nothing, whether or not a link was made or undone in between. A later export is a new batch and follows the links that stand then.

Events are not moved. What was recorded on the alias before the link stays on the alias, and what was recorded on the kept character while a link stood stays there after an unlink. So directly after linking, the kept character shows its own last observations; the next import of the renamed character brings it up to date, including its new name. Ledger lines and history recorded for the alias before the link stay on the alias entry and are not shown under the kept character.

`CharacterDetail` keeps the account alias and source key of its own stream when an observation was routed to it (`IdentityRoutes.IsRouted`). A workspace export therefore still writes each entry under its own key.

The addon farm session import resolves its character through the same routes. The import preview counts a linked alias as a known character.

### Archive

`ArchiveCharacter` and `RestoreCharacter` append `CharacterArchived` and `CharacterRestored` on the character. An archived character keeps every observation, and imports still add to it.

`CharacterDirectoryEntry` and `CharacterDetail` carry `RetiredAt`, set while the entry is archived or a linked alias. Retired entries are left out of:

- the roster and everything built on `CharactersInWorkspace` or `PinnedSections` (roster, Today summary, gold goal progress and feasibility, the "unmapped character" inbox rows);
- `AccountSnapshot`, the shared current-state read behind Today's advice, holdings, professions, workshop, search and the goal tree;
- account currency totals, Today's instance advice and the data-quality evidence;
- Today's timer and reminder candidates for that character. Reminders for the whole workspace stay.

Queries that read a character by id still return a retired character. Workspace queries outside the list above (mail routing, restock, gear sets, agenda timers, auctions, drop attempts and others) are not filtered yet.

Archiving is offered for characters not observed for 30 days. The threshold only decides which characters are listed; nothing is archived on its own.

### Suggestions

`IdentityReviewForWorkspace` computes suggestions on read; none are stored. A pair is suggested only when all of these hold:

- both entries are on the roster, neither is an alias, and the later one is not already the kept side of a link (a kept entry can be the earlier side again);
- the same account alias;
- the same known class;
- the same known race, unless both factions are known and differ;
- the same region and ruleset where both are known;
- both levels known and the later one not lower;
- the earlier entry was last observed before the later entry was first observed.

Unknown is never a match. `CharacterDetail.FirstObservedAt` is new; an entry without it is never the later side of a suggestion. Each suggestion says how many other suggestions share one of its entries, and the screen warns when that is above zero. At most 50 are returned.

`DismissCharacterLinkSuggestion` records `CharacterLinkSuggestionDismissed` on the workspace so the pair is not suggested again. It does not prevent a later link. A workspace keeps at most 5000 dismissed pairs.

The data-quality inbox lists each suggestion as one row that opens the review on the Characters page. The inbox cannot confirm a link. On the Characters page, linking takes two clicks; the second states what will happen.

### Workspace export and import

The export gains an optional trailing section `characterIdentityDecisions` (`links`, `dismissed`, `archived`), by old workspace character id; the schema version stays 2. Only decisions about characters that are in the file are written.

Import follows [ADR 0136](0136-workspace-import.md): the section is validated before anything is planned.

- Refused: an empty id, a link or dismissed pair naming one entry twice, an alias linked twice, a chain (an alias that is also a kept entry), a repeated dismissed pair in either order, a repeated archived id, or a list over its cap (5000 links, 5000 dismissed pairs, 5000 archived).
- Left out and counted (`identityDecisionCharacterNotFound`): a decision naming a character the file does not identify, or a link that would repeat an alias or form a chain once ids are mapped to the new workspace. No event names a character the new workspace lacks.

Ids are mapped through `characterIdentities`. A restored link appends the same two events as the live command, at the exported time. The file holds each entry under its own key, so a later SavedVariables import into the restored workspace derives the alias identity and is routed to the kept character again.

## Consequences

- Linking does not merge past observations. A player who wants the alias's earlier history under the kept character cannot have it; the alias entry still holds it and is reachable by id and after an unlink.
- After an unlink, the kept character keeps the name it was last observed under, until its own key is observed again.
- A retired character's gold and items are not in totals, holdings or Today. A player who archives a bank alt hides its stock; restoring brings it back.
- Existing `CharacterDetail` rows have no `FirstObservedAt` until their streams are reduced again, so they are suggested only as the earlier side.
- Workspace deletion clears the links; `CharacterIdentityLedger` is removed with the workspace.
