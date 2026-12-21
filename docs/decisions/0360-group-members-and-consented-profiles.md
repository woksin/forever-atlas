# ADR 0360: Group members and consented profiles stay private and local

**Status:** Accepted, delivered for group members (B-628, R7-00). Also applies to the consented-profile file and council board (R7-03, R7-05).

## Context

The group features of round 7 (loot split, loot rules, council) need a name for each person the player plays with. Players met ([ADR 0256](0256-players-met-opt-in.md)) holds third-party names for 30 days and only from the addon's observation of the player's own group. A split or a council outlives that, and the player wants to type the labels themselves ("Tank Dave"). MASTER_SPEC allows a raid roster "only if group members consent" (§ raid prep) and forbids the addon to collect other players' identifiers or chat (§ addon).

## Decision

- **Group members.** A group member is a label the player types, with an opaque `GroupMemberId`. Labels live only in `group-members/<workspaceId>.db` next to the local Chronicle data, one SQLite file per workspace with secure deletion, written and read through loopback-only commands and queries.
- **Never elsewhere.** Labels are not in Chronicle events, command audits, workspace exports, snapshots, backups, the offline archive, MCP tools or the assistant context. Chronicle holds only `group-member-forgotten` (opaque id, used as the erasure cutoff) and `group-members-pruned` (opaque ids). Forget and prune are event-first: the command or retention records the fact, then the `maintain-private-group-members` reactor deletes the rows, so redelivery is harmless. Later features store `GroupMemberId`s only and resolve labels at read time; an unknown id reads as "Forgotten member".
- **Retention.** A label is kept while an open split or an active council references it (the `IGroupMemberReferences` hook) and is pruned 90 days after its last use. The player can forget any member at any time. Workspace deletion and erasure remove the file.
- **Prefill.** The screen may offer names from Players met when that history is enabled. Nothing is copied until the player picks one, and the pick fills the typed label.
- **Consented profiles.** Data about another person enters Atlas only as a file that person chose to hand over, stored privately and locally under the same rules. Their data is never Shareable by default and never uploaded. The council stores one profile per workspace member in `group-council-profiles/<workspaceId>.db`, a separate secure-delete SQLite file guarded by the group-member lock. Only operation-backed, count-only `council-profiles-imported` and `council-profiles-forgotten` facts reach Chronicle. Profiles do not leave this store through exports, snapshots, backups, or advisor surfaces. The player can forget one or all profiles. The board excludes profiles from sorting after their UTC valid-until day; private retention prunes them 30 days after they expire. If the file omits its validity, the board explicitly marks the default (import date plus 14 days) as assumed. Workspace deletion and erasure remove the file. Council-entered sorting inputs last only in the open board, never in storage or the decision log.
- **Addon.** The addon collects nothing new. MASTER_SPEC's ban on collecting other players' identifiers or chat stays as written.
- **Scoped amendment.** The raid-roster sentence is read as satisfied by typed local labels and by files members hand over themselves; no provider data and no addon observation is involved. The addon rule is unchanged for R7-00 to R7-05; an in-game opt-in channel (R7-06) needs its own amendment and ADR first.

## Consequences

- A second private store copies the Players met pattern, so the same review, erasure and export-allowlist rules apply.
- Old records show "Forgotten member" after forget or prune; they stay readable by id.
- Labels are not recoverable from a backup or an export. A player who restores on another machine retypes them.
