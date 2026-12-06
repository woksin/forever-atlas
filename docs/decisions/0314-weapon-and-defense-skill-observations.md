# ADR 0314: Observe weapon and defense skill lines

Status: Accepted, unverified (B-509).

The addon reads the Classic-style `GetNumSkillLines` and `GetSkillLineInfo` signatures without expanding headings or invoking any protected action. It reuses the observed profession heading recognition and the Professions collection toggle. The optional SavedVariables `weaponSkillLines` v1 section stores up to 96 visible non-profession rows with their client text, base rank, optional maximum and observation time. It is always partial. A missing API, unreadable list or lack of visible rows does not produce an empty snapshot; a missing row cannot prove a skill is untrained. The signatures, events and heading conventions are unverified on Forever; unrecognized localized profession headings may be misclassified. No skill catalog is inferred.

Import stores `weapon-skill-lines-observed` on the character stream. Characters shows the most recent dated snapshot (including linked observations) and its age; older exports and omitted sections cannot overwrite newer evidence. A separate, optional preference holds one exact trainer service name, clearable independently of the snapshot. Matching ignores case and surrounding whitespace. Only an explicit `available` or `unavailable` service in the latest retained matching B-436 visit flags the type as untrained **at that visit**. `known`, conflicting or missing states cannot produce that flag. Nothing here trains the player or claims the visit reflects their current skill.

`tracked-weapon-type-set` is a character-stream edit and can be undone in Recent Changes. Both events follow character ownership for erasure. Backups retain the observations and the optional `trackedWeaponTypes` placement list; merges can add a preference where none is saved and do not overwrite a conflicting preference. The warning is recomputed from evidence, not saved in the backup.

Fresh demo workspaces include fictional ranks and an axes service for Demo Ember; track `Sample axes` to see the dated flag. Builds, generated proxies, browser behavior, replay/restore, and WoW Forever client behavior remain unverified.
