# ADR 0151: Source preference per character section

## Status

Accepted. Not built, tested or run; the generated Arc proxy (`Sources.ts`) and live behavior are unverified.

## Context

Several import sources observe the same facts about a character: the own addon (`forever-atlas-addon`), Alts Forever, AltStable, Syndicator, BagSync and DataStore/Altoholic. Backlog B-340 asks that when they disagree, the player sees each value with its age and source and can pin the one to trust.

How imports merge today:

- Every source appends the same observation events to the character's event source. Nothing is deduplicated at append time beyond the batch id.
- `CharacterDetail` and the character directory keep **one** observation per section. `SectionMerge.ShouldReplace` picks it: known beats unknown, newer beats older, and on a tie complete beats partial. `SectionProvenanceMerge` adds one rule for sources that never date their data (see [Syndicator](../integrations/syndicator.md), [BagSync](../integrations/bagsync.md)). Quantities from two sources are never added.
- Every other screen that shows gold, professions or bag contents reads `CharacterDetail` (directly or through `AccountSnapshot`), so that one choice decides what the whole app shows. The losing observation is dropped from the read model and is only in the event log.
- Market prices have a ranked source preference ([ADR 0118](0118-market-price-source-preferences.md)); character sections have none.

So the newest observation always wins and the player cannot see that another source said something else.

## Decision

**Which sections.** Gold (copper), professions, bags and bank. These are the sections that more than one adapter writes and that the merge rule reduces to one value. Not included, because there is no competing value to choose between or the section already has its own rule: equipment (in practice one source), mail and own auctions (expiry-driven, an old observation is wrong rather than different), non-copper currency balances, lockouts, quests, reputation and played time. Bank is listed separately from bags because it is a separate section with its own age.

**Keep the latest observation per source.** `CharacterDetail` gains `Sources`: for each of the four sections, the latest observation of each source (at most 8), with the merge rule's choice first. `SourceCandidates.Observe` applies the existing merge rule twice: against the current choice, to decide whether the observation becomes the choice, and otherwise against the same source's earlier observation, to refresh it. `ProfessionsObserved` gains an optional `Source`, set by the import; older events have none.

**Default unchanged.** With nothing pinned, the section shown is the first candidate, which is exactly what the merge rule chose before. A character with one source per section and no pin stores no `Sources` at all.

**Pin per character and section.** The command `PinSectionSource(CharacterId, Section, Source?)` records `SectionSourcePreferenceSet` (`section-source-preference-set`) on the character's event source; a null source clears the pin. It is per character, not per workspace, because adapters cover characters unevenly (one alt may only ever be seen by Syndicator), the observations and the read models are keyed by character, and a workspace-wide default would silently change characters the player did not look at. A workspace default can be added later as a fallback under the character pin.

**What a pin does.** The section shows the pinned source's latest observation for as long as that source has a usable one, even when another source is newer. Because the pin is applied in `CharacterDetail`, everything that reads it follows: net worth, gold goals, holdings, storage and the professions views. The directory table is not changed (see below); directory rows get the pinned gold, bags and bank from the character when they are read. The pin never changes or removes an observation, and observations from different sources are still never added together.

**Unknown stays unknown.** A source can be pinned only if it has a usable observation of the section: completeness not unknown, and for gold an observed amount. If the pinned source has nothing usable, the section falls back to the merge rule's choice; it is never shown as unknown or zero because of a pin. Observations that name no source (old events) cannot be pinned.

**What is shown.** The computed query `SourcesForCharacter` returns only sections where at least two named sources hold a usable observation, or where a pin exists. Each source is listed with its value (copper; skills; number of different items and total quantity), observation age, completeness, a stale flag after seven days, whether it is in use and whether it is pinned, plus whether the sources disagree. Disagreement compares copper, profession skill levels, and summed quantity per item. The panel is on the character page and renders nothing when there is no overlap. English and Norwegian Bokmål.

**No schema change for the directory.** The character directory is a SQLite table. Chronicle adds a missing column only when its sink opens and the app runs no EF migrations, while some readers (the Advisor roster query) materialize rows through EF directly and would fail with `no such column` on an existing database. So the directory keeps storing only what the merge rule chose, and its reducers ignore the pin. `PinnedSections` overlays the pinned sections from `CharacterDetail` on read: in `CharactersInWorkspace` (roster, Today summary, import previews), the gold goal overview, behind-goal scopes and feasibility, the goal tree, and the Advisor's roster, inventory and Today reads. Only characters that have a pin are touched; a workspace without pins gets the stored rows unchanged. `CharacterDetail` is a document, so its new `Sources` property needs no schema step.

**Workspace export and import ([ADR 0136](0136-workspace-import.md)).** Export writes the optional trailing section `sectionSourcePreferences` (`characterId`, `section`, `source`), only when something is pinned. Import maps the character id, caps the array at 4 per character and validates every entry before leaving any out. The file is refused for a missing or undefined `section` (the property is a nullable enum so that an absent one is not read as gold), an empty character id, a duplicate character and section, or a source name the live command would not accept. Pins for characters not in the file are left out with a preview warning. A source name follows one rule, `PinSectionSourceValidator.IsSourceName`, in both the live command and import: not blank, at most 100 characters, no control characters, compared as recorded and never trimmed, so every pin the command records can be exported and imported again. No source clears a pin and is valid for the live command only. The command's state check (the source must hold an observation) is deliberately not applied on import: a workspace file carries one merged observation per section under the source `workspace-snapshot`, so the pinned source has no observation in the new workspace until it is imported again. Until then the section shows what the file held, which is the value the pin had selected at export time.

## Consequences

- `CharacterDetail` grows for characters seen by several sources: up to 8 retained bag and bank item lists each. The cap bounds it.
- Candidates exist only from the first projection that includes this change; a replay rebuilds them for older events. Until then a section shows one source and no comparison.
- Old `ProfessionsObserved` events have no source, so professions can be compared only between imports made after this change.
- The gold history, currency history and ledger read models are unchanged: they record observations as they arrive and are not re-derived from the pin.
- A pinned source that stops being imported keeps its last value in use. The row shows its age and a stale flag; removing the pin restores the newest observation.
- Keeping the newest 8 sources can drop a pinned source's observation if a character is ever seen by more than 8 sources; the section then follows the merge rule until that source is imported again.
- Directory readers that do not go through `PinnedSections` (timers, played time, raid assignment lookups, the agenda and addon exports) see the merge rule's gold and bag ages; none of them shows those values. A new reader of directory gold must use `PinnedSections`.
- The overlay reads the workspace's characters that hold `Sources` beside the directory rows, one extra read per query.
- Adapter display names in the panel are a fixed list in the text catalog; an unlisted source id is shown as recorded.
