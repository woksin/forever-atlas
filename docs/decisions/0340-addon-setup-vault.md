# ADR 0340: Private addon setup vault

**Status:** Implemented, unverified ([B-539](../product/BACKLOG.md)).

## Decision

Settings offers a vault for the selected real workspace. Players record a name, an addon (WeakAuras, Plater, DBM or BigWigs), optional class and role tags, and short notes. Each entry needs a pasted import string, a profile name, or both. Search matches names, tags and notes only, never the import string. The app preserves the original string as opaque text, renders it only in a read-only monospace field, and copies it to the clipboard on request. It does not decode, interpret, execute, or apply addon setups.

The vault allows 200 entries, at most 64 KiB of UTF-8 per import string, and 512 KiB total UTF-8 across current entries, including metadata. The private, no-store loopback write endpoint caps JSON at 420 KiB (allowing worst-case JSON escaping and the metadata envelope). The existing 16 MiB workspace file limit and route-specific upload envelope still apply; only the vault string's JSON token allowance in workspace backups needs to account for escapes. No global or other upload limits were raised.

Save, remove and restore events carry the workspace ID and are registered for workspace erasure. Recent Changes labels show only the entry name. The undo journal keeps revision pointers, not setup details: undo checks the current entry and vault caps before restoring a prior revision or removing a newly created entry. Backup and merge restores do not create user-edit undo entries.

## Disclosure and portability

Only the local vault endpoint and the player's own workspace backup paths opt in to vault data. The workspace backup includes the current entries, not their edit history. Restore validates the allowlisted fields, unique IDs and limits. Selective merge adds new IDs only, reports collisions as conflicts without comparing string values, and refuses choices that exceed the destination's caps. Demo workspaces do not expose or receive vault data.

The vault stays out of shared workspace search and the Advisor evidence/tool catalog, so it cannot be selected for provider or MCP reads. `AdvisorApi` and `McpDisclosure` deny the vault fields at their egress boundaries. `BundleContents` excludes the vault from the support section allowlist and refuses sections carrying vault fields; `DiagnosticsRedaction` masks those keys as a fallback. The save payload and workspace import content are not audited. Vault content is not sent to an AI provider, included in MCP results or reported in diagnostics. Backups are private, not shareable setup exports; they contain literal strings and must be kept private by the player.
