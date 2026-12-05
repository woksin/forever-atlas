# ADR 0120: Secondary and class professions as a computed view over reported profession keys

**Status:** Accepted for B-211 (MASTER_SPEC §11.7). Not built, tested or exercised in game.

## Context

Professions are modelled as opaque string keys. `ProfessionsObserved` carries `{ professionKey, skill, maxSkill }` rows, manual entries carry the same, and `ProfessionState` merges them into one effective skill per character and key. Nothing distinguishes a primary profession from a secondary one.

What the repository's sources actually report:

| Source | What it reports | Secondary / class skills |
| --- | --- | --- |
| Forever Atlas addon (`Observers/Professions.lua`, [SavedVariables v1](../integrations/addon-savedvariables-v1.md)) | Only the profession whose own Trade Skill or Craft window is open: `legacy:<name from GetTradeSkillLine / GetCraftDisplaySkillLine>` or `skill-line:<id>` from `C_TradeSkillUI.GetBaseProfessionInfo`, with rank and max rank. Section is always partial. | A skill with such a window can arrive as `legacy:<client name>`. Fishing and Lockpicking have no such window, so the addon never reports them. |
| [Alts Forever](../integrations/alts-forever.md) | `profs` / `profMax` maps keyed by a name string; partial. | Whatever names upstream writes. The pinned schema does not say which skills are included. |
| [BagSync](../integrations/bagsync.md) | `professions[skillLine]` exists upstream. | Not read by the importer. |
| Manual entry | Free-text key, skill, optional maximum. | Any. |

No source in the repository documents trainer locations, training costs, level or skill requirements, recipes for secondary professions, class skill caps, or a skill-line enumeration API. The only skill-line id present is Fishing `356` (GatherMate2 ranking).

## Decision

- **No new events, commands or stored read models.** `SecondarySkills` (`Professions/Secondary/Overview`) is computed on read from `AccountSnapshot` and `ProfessionState`, like `ProfessionMatrix`. Nothing carries a new workspace id, so `Deletion.cs` is unchanged.
- **Classification by key, on the read side only.** `SecondarySkillRules.Classify` strips `legacy:`, lower-cases, and recognises `cooking`, `first aid`, `fishing` (also `skill-line:356`) as secondary and `lockpicking`, `poisons` as class skills. `ProfessionKeys.ForRecipeCatalog` is not changed because it feeds recipe event stream identity. Two reported keys for one skill on a character collapse to the one with a known, newest skill.
- **English names only.** There is no localization table, so a non-English client name stays an opaque primary-matrix column.
- **Class skills only where reported.** A class skill column exists only when some source or manual entry reported that key. Nothing is derived from class or level. Class skills get no rank or next step.
- **Rank caps** Apprentice 75, Journeyman 150, Expert 225, Artisan 300 are used and labelled "Classic Era rule, unverified on Forever" in the read model, screen and Today evidence. The rank is read off the reported maximum by exact match only. A missing or non-matching maximum gives rank unknown; the rank is never guessed from the skill.
- **Next training step** names the next rank and its cap only. Trainer, cost and requirements are shown as unknown.
- **Near cap** is within 10 points of a cap that a further rank raises. This margin is an app choice, shown as such.
- **Today hint.** `SecondaryTrainingAdvice` adds a `profession-training` activity for a near-cap skill whose observation is currently known (not stale). It is `inferred`, carries an unknown prerequisite (so it is not presented as ready to do), claims no gold and links to `/professions`. The new kind is appended to `ActivityKinds.All` so playstyle filters can exclude it.
- **Existing matrix unchanged.** A reported secondary key still appears as a column in the primary matrix as before. The manual form offers `cooking`, `first aid` and `fishing` as suggestions.

## Blocked or unknown

- Fishing and Lockpicking from the addon: needs a skill-line observer. No skill-line enumeration API is documented in the repository, so none was added.
- Which skills Alts Forever writes into `profs`: not stated by the pinned schema notes; needs a real file.
- BagSync `professions[skillLine]`: importer does not read it; key and value shape are not verified.
- Skill-line ids for Cooking, First Aid, Lockpicking and Poisons; localized names.
- Trainer locations, costs, level and skill requirements, how each rank is obtained, recipes and reagents for secondary professions, class skill caps.
- Whether the 75/150/225/300 caps hold on Forever.
- The demo fixtures contain no secondary profession, so the demo workspace shows the panel with every cell unknown.

## Consequences

The screen is useful as soon as any source or manual entry reports one of the recognised keys, and says unknown otherwise. Verifying a further source or rule later means extending `SecondarySkillRules` or an importer; the view needs no migration.
