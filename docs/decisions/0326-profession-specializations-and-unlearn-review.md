# ADR 0326: Record specialization notes, show observed sources, and review hypothetical drops

B-526 · Implemented, unverified

## Specializations

Keep one editable note per active character and normalized profession. A player can type a manual note, or attach provenance by selecting an exact service name marked known in that character's latest retained matching trainer observations. A known trainer service does not establish that it is a specialization; the player makes that classification. Retain its trainer and visit time as evidence for the note, not as a live fact. Never infer a specialization from a recipe, difficulty color, or copied rule from another WoW version. A new scan neither overwrites a note nor makes a missing note a claim that the character has no specialization.

Record and clear on the character stream, guarded by character and workspace state. Both changes support optimistic journal undo and workspace erasure. Private backups carry bounded note sets as an optional section without a format-version bump. Restore remaps owners, skipping unavailable characters. On merge the character's set is one unit: keep the destination's existing set, and add an incoming set only to an empty destination. Recheck the destination at append time. A clear is not a deletion instruction in a backup.

## Acquisition sources

For a named observed recipe, show exact trainer service-name matches across active characters in the workspace. Match retained recipe-vendor listings by recipe name (with or without a pattern-type prefix); other merchant listings can contribute by the matching observed item ID. Spell, pattern-item and crafted-output IDs are different identities. Keep trainer and vendor, reporter, timestamp, and the retained status, cost or stock where available. No match, name, or live proof means unknown, not unavailable. These are bounded name-based leads, not a verified mapping, complete source list, or guaranteed offer. The fixture catalog does not supply these claims.

## Hypothetical drops

There is no drop, unlearn, or train operation. The profession panel shows known recipe names to check, observed skill and retained difficulty-scan context where available. It warns about possible losses and the opportunity cost of switching. The user must acknowledge the warning before seeing the planning recommendation; the acknowledgment is not persisted or sent to the game. Which recipes, ranks or cooldowns would be lost, future fees, and real Forever recovery rules remain unknown.

New demo loads include a fictional recipe with trainer, pattern merchant, and difficulty observations. In Demo Aster's tailoring panel, `Sample stitch specialization` also exercises saving a note with trainer evidence. Existing demos are not backfilled. App builds, generated proxies, browser behavior and live Forever behavior were not verified in this slice.
