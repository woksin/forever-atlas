# ADR 0185 — Class and role restock templates

**Status:** Accepted for B-381. Not built, tested or run on this track.

## Context

Alts of the same class or role often need the same stock. Copying profiles makes changes hard to propagate and leaves newly imported alts without targets. The observed item catalog supplies item identity; Atlas does not ship target lists.

## Decision

- Inventory → Restock lets the player name, edit and delete workspace templates. A template can target an observed roster class, a role assigned with [ADR 0169](0169-character-roles.md), or both. Class matching is case-insensitive; specifying both requires both to match. No role is inferred. Unobserved classes are not offered in the class picker; already saved class choices remain editable if the last active member leaves.
- The workspace stream records `restock-template-saved` and `restock-template-removed`. An edit replaces one template by its ID. There are up to 30 templates per workspace and 1–50 distinct observed catalog items per template. Each target has a quantity of 1–1,000,000 and an optional note. The workspace-scoped read model is removed on workspace deletion.
- Active characters inherit matching targets on read. Archived and linked-away entries do not inherit, and no per-character profile events are written for a template. New observations, role changes, restores and unlinks can change matching without reapplying anything by hand. A role-scoped template applies only after the player assigns the role.
- **Precedence is per item:** an explicit personal target wins, including its quantity and note, even when the quantity is lower. Otherwise the highest matching template quantity wins (not the sum); ties take the note from the lowest template ID so replay and import agree. Clearing a personal target reveals the inherited value. The personal editor and bulk-copy action use only stored personal targets. A raid checklist adds personal targets only for requirements not met by the effective targets.
- Restock shortfalls, stock protections (Sell, Storage and Mail) and recommendations use effective targets. Bag/bank evidence rules are unchanged. The addon target file keeps its existing 100-restock-row cap and refuses oversized files rather than silently dropping targets.
- Export schema 2 adds optional `restockTemplates`, separate from personal `restockProfiles`. The export carries item IDs, template IDs and saved times and refuses a backup without every referenced catalog item or beyond the import caps. Import into a new workspace validates templates and their item IDs against the imported catalog, then replays them on the new workspace stream. Old files need no template section. Merge into an existing workspace reports templates as not merged in v1.

No shipped item lists, seeded templates or automated game actions.
