# ADR 0191 — Merge the remaining player-entered sections

**Status:** Accepted for B-388. Not built, tested or run on this track, and no specs are written for it.

## Context

[ADR 0161](0161-workspace-merge-import.md) merges a workspace export into an existing workspace. Its first version left out the sections added after it or judged risky: planned week blocks, character identity decisions, character roles, wanted items and character gold reserves. [ADR 0185](0185-class-restock-templates.md) later added restock templates, also left out. A file that held them named them in the preview as "not merged".

## Decision

These six sections now merge under the rules of ADR 0161. Nothing the workspace holds is removed. A plan either applies as one append or is refused.

| Section | Same entry when | Choices | A differing entry |
| --- | --- | --- | --- |
| Planned week blocks | same character (account alias + source key), day, start minute, kind and normalised title | skip, add new | keeps the workspace's block |
| Character roles | same character as the workspace resolves it | skip, add new and keep mine | keeps the workspace's roles |
| Character gold reserves | same character as the workspace resolves it | skip, add new and keep mine | keeps the workspace's reserve |
| Wanted items | same owner as the workspace resolves it, and item id | skip, add new and keep mine, take the file's | keeps the workspace's, or takes the file's target and note |
| Restock templates | same template id | skip, add new and keep mine, take the file's | keeps the workspace's, or takes the file's whole template |
| Character identity decisions | link: same alias; dismissed suggestion: same pair in either order; archive mark: same character | skip, add new | never changed (see below) |

### Protected reads

`MergeWorkspaceExport` now also injects `WantedList`, `CharacterIdentityLedger` and `RestockTemplateBook`. All three are keyed by the workspace, so Chronicle guards the append against a change to any of them, and the comparison takes these sections from them and not from the advisory read. That is why wanted items and restock templates can offer "take the file's".

Roles, gold reserves and archive marks are recorded on each character's own stream. Week blocks have a stream each. The comparison reads them as an advisory snapshot, as ADR 0161 does for leveling preferences, so they are add-only: a role set or reserve is written only for a character that has none in the snapshot. A value the player sets between the read and the append can be replaced by the file's value for that one character. This is the same accepted limit as the other snapshot settings of ADR 0161.

### Routing by character lookup

Every entry is placed on the character the workspace resolves, through the confirmed links of [ADR 0160](0160-character-identity-hygiene.md).

- Roles, a gold reserve or a wanted item of a character the workspace linked into another are compared with, and recorded on, the kept character. When the file has a row for both, the kept character's own row stands. The other is shown as differing and is never recorded, so two rows never write one entry.
- A week block is never moved to another character. A block for a character the workspace linked away or archived is left out.
- Nothing is entered for a character the workspace archived. The live commands refuse that too.
- In a merge these sections only resolve a character through the file's identity rows, so the preview and the builder agree on which character it is.

The preview counts such rows as "different", not "new", and the left-out warnings give the reason: `weekBlockCharacterRetired`, `characterRolesCharacterRetired`, `characterGoldReserveCharacterRetired`, `wantedItemOwnerUnavailable`.

### References

- A wanted item or a restock template needs every item it names in the workspace's observed catalog, or in the item catalog section merged in the same plan. Otherwise the wanted item, or the whole template, is left out with `wantedItemNotInCatalog` or `restockTemplateItemNotInCatalog`. No template is saved in part. A new-workspace import still refuses such a file.
- Week blocks hold no goal reference. Their character is checked as above.

### Identity decisions

A merge only adds decisions the workspace lacks. It never unlinks, restores or re-points. The section is never chosen for the player: the suggested choice is skip, because a link or an archive mark takes a character off the roster.

A decision is shown as differing and is not recorded when:

- the workspace linked the same alias to another character;
- it names an entry the workspace has linked into another (a link, dismissal or archive mark on a retired alias is not moved to the kept character);
- it would link away a character that other entries are linked to, or link to an alias (one step must resolve every identity, as the live command requires);
- the character is already archived.

The builder checks the same again against the workspace's links and archive marks and leaves such a decision out with `identityDecisionNotApplicable`. A decision about a character the workspace does not hold is left out with the existing `identityDecisionCharacterNotFound`.

Entries the workspace already placed on an alias stay where they are when a merged link retires it, as with a link made in the app.

### Caps

A section that would pass its cap is refused as over limit and can be skipped: 500 wanted items, 30 restock templates, 5,000 dismissed suggestions (links and archive marks are not counted against that cap), and the import limit for week blocks. The whole plan must also fit in one append.

### No duplicates on re-import

- The merge ledger closes a section for a file once it wrote an entry (ADR 0161).
- A merged week block gets an id derived from the file's fingerprint and its old id. A later export of the same block compares as identical by character, time, kind and title.
- Roles, reserves, wanted items and templates are keyed by character, by owner and item, and by template id. Writing one again replaces the same entry.
- Links, dismissals and archive marks the workspace holds compare as identical and are not written again.

### Preview and apply share one plan

The preview is planned by the code that applies the merge. `WorkspaceMerge.Read` runs the same `Planned` step as `MergeWorkspaceExport` for the choices shown and reports, per section, what that plan records (`Writes`) and leaves out (`LeftOut`), with the plan's warnings. `PreviewWorkspaceMerge` takes optional `Choices`; without them it previews the suggested choices. The screen asks again whenever the player changes a choice and waits for the answer before it lets the player merge.

So these are never counted as written: a wanted item or template whose catalog import is skipped, a row for a character the same merge archives or links away, and a repeated week block. The new, already there and different counts still describe the comparison; "this choice records" describes the merge.

A choice the merge would refuse for its own section (not offered, merged before, blocked, over its cap) is previewed as skip. If the plan as a whole would be refused, the preview carries the refusal and the screen does not offer to merge.

### Review changes

- **Week blocks:** blocks of the file with the same character, day, start minute, kind and title are one entry. The first stands; the others are shown as differing and never recorded.
- **Linked alias and kept character in one file:** both identity rows map to the kept character. The confirmed link explains it, so the file is not refused.
- **Order:** a merge resolves the identity decisions it takes before the other sections. Week blocks, roles, gold reserves and wanted items for a character that this merge archives or links away are left out with the retired warnings. A new-workspace import keeps its order.
- **Archived ends:** a link from or to a character the workspace archived is shown as differing and is not recorded.
- **Caps in the preview:** a section whose held plus incoming entries pass its cap is marked `OverLimit` with its `Limit`, and offers only skip. The merge still refuses such a choice as a whole.

### Still not merged

World buff timer events and loot log observations. A workspace keeps a fixed number of these per account and drops the oldest past that, so a merge could lose events unseen. They come in again through the SavedVariables import. The preview and the result still name them.

## Events

No new event type and no payload change. A merge records the events a new-workspace import records for these sections: `week-block-placed`, `character-roles-set`, `character-gold-reserve-set`, `wanted-item-set`, `restock-template-saved`, `character-identities-linked`, `character-identity-absorbed`, `character-link-suggestion-dismissed` and `character-archived`, together with `WorkspaceExportMerged`.

## Workspace deletion

No new stream kind. Merged week blocks use the `imported-week-block` id derivation a new-workspace import uses, with the file's fingerprint added.

## Consequences

- A new-workspace import is unchanged, except that it shares the builder code paths; the new checks apply only when merging.
- Differing roles, reserves and week blocks cannot be taken from the file. The player edits them by hand.
- Merging identity decisions is all or nothing per section: new links, dismissals and archive marks are added together.
- The merge has no specs. Follow-on work: a spec harness that builds a `WorkspaceMerge` without the database-backed export reader, then specs for re-import, routing, caps and the left-out rules.
