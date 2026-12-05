# ADR 0169 — Player-assigned character roles

**Status:** Accepted for B-362. Not built, tested or run on this track.

## Context

Players use alts for different jobs. A roster observation does not establish a character's job, and [identity links and archive](0160-character-identity-links-and-archive.md) can remove an entry from the active roster without deleting it.

## Decision

- The Characters page lets the player set any combination of main, banker, crafter and farmer, or clear all roles, and filter the roster by role. These are workspace preferences, not observed game facts. More than one character can have the same role.
- `SetCharacterRoles` validates the workspace, active character and complete set of roles. It appends `CharacterRolesSet` (`character-roles-set`) to that character's stream only when the set changes. The roster retains the assignment across later observations. The command does not accept edits to retired characters.
- Role consumers use the active directory (`RetiredAt` is null). Linking does not copy or combine roles. An archive or link hides the assignment; restoring or unlinking brings it back if the character is active again.
- Mail routing lists bankers first for item rules and crafters first for saved-plan inputs, but leaves the recipient to the player. Restock starts on a banker when no character was selected. In the Today login route, main breaks otherwise equal ties; due reasons, evidence freshness and the time budget still apply. Roles do not establish eligibility or change any saved rules or profiles.
- Workspace export adds optional `characterRoles` to schema version 2, keyed by the old character ID. It includes non-empty assignments on retired entries so archive/restore and link/unlink still work after import. The import validates all rows, maps IDs to the new workspace, warns and skips unrecognized characters, and refuses duplicate rows or invalid roles. Older files require no roles. Workspace deletion covers the assignment on the existing character stream and removes its character projection; the directory overlays roles without a new table column.

No custom tags, role inference, or automated game actions.
