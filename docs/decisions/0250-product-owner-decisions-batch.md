# ADR 0250: Product owner decisions batch

**Status:** Accepted, 2026-12-05. Decided by the maintainers under the product owner's delegation ("do what you think is right and best"). Nothing described here is built yet; each item says what to build.

Each section quotes the open question from [the backlog](../product/BACKLOG.md) and records the answer.

## B-399 Workspace on more than one computer

**Question:** "is a shared workspace file in a player-synced folder acceptable (concurrent writers corrupt SQLite and Chronicle files), is export and merge the supported answer, or is a sync service in scope given the local-first and no-required-account principles (§3, §17)?"

**Decision:** Export and merge is the supported way to use one workspace on two computers. A workspace database inside a cloud-synced folder is not supported. The app warns when the workspace path matches a known synced-folder location but does not block. No sync service is in scope.

**Reason:** SQLite under file sync can corrupt, and a sync service conflicts with local-first and no required account.

**Build:** a path check at workspace open that shows a warning naming the risk and pointing to export and merge; a short documented export-and-merge routine (builds on B-347, B-388).

## B-401 Workspace equipment warning thresholds

The MCP twin that consumes this policy is tracked separately as B-486 ([ADR 0286](../adr/0286-group-run-prep-and-ruleset-filters.md)).

**Question:** "should equipment warning thresholds (today browser-local) become workspace settings that the screen and the tool both read, or should the tool take explicit thresholds per call and report that it did so?"

**Decision:** Thresholds become workspace settings. The screen and the MCP tool both read them. The tool takes no per-call thresholds.

**Reason:** one source means the screen and the assistant never disagree.

**Build:** move the thresholds from browser-local storage to workspace settings, migrate the existing local value once, and register the read-only tool with the thresholds named in its result.

## B-406 Accessibility settings scope

**Question:** "should these settings follow the person across devices (stored in the workspace, restored by backup and merge) or stay with each device, given that a shared workspace on several computers is itself undecided (B-399)?"

**Decision:** Stored per workspace, so they follow the person through export and merge. An optional per-device override wins on that device.

**Reason:** B-399 is now decided, and a large display at home and a laptop elsewhere need both a shared default and a local exception.

**Build:** workspace-level preference values included in export, restore and merge; a per-device override in browser storage; a reset for each layer.

## B-414 Evidence staleness limits

**Question:** "is a player-set limit acceptable when it can make old data look current, and if so, what ceiling stops a limit from hiding that a price is weeks old?"

**Decision:** The player may set limits. Each limit has a hard ceiling of twice the default. Anything older than the default still carries a visible "older than default" label, so old data never looks current.

**Reason:** a monthly player should not see everything flagged stale, but age must stay visible.

**Build:** limit settings that clamp to the ceiling, the default shown beside the chosen value, the label on figures older than the default, and a mark on any figure judged under a custom limit.

## B-416 Hardcore ruleset

**Question:** "should Atlas only record facts (ruleset label, death, retired flag), or may it also evaluate rules such as self-imposed challenges, and who owns that rule text?"

**Decision:** Facts only: deaths, level and played time as observed. Atlas never evaluates rules or claims eligibility.

**Reason:** Blizzard has not published the rules, and Atlas should not own rule text.

**Build:** the retired flag, death record link (B-415) and run timeline from observed facts, with no rule evaluation.

## B-421 Guild points

**Question:** "should Atlas hold even a player-typed copy that can go stale, and if so with what maximum age before it is hidden?"

**Decision:** A player-typed copy is allowed and always shown with its age. After 14 days it is hidden from summaries. It stays in history and is shown there as expired.

**Reason:** the number is useful near the raid plan, but a stale copy of the guild's data must not look current.

**Build:** separate balances per character and guild with the entry date, an expiry rule at 14 days, and no addition to gold or any other balance.

## B-422 Guild bank

**Question:** "should guild bank contents count toward holdings, reservations, restock gaps and net worth, or stay a separate reference list that never counts?"

**Decision:** A separate, labelled reference list. It never counts toward holdings, reservations, restock gaps or net worth.

**Reason:** guild stock is shared and others can take it.

**Build:** a labelled "guild bank" source in Inventory with tab names and age; unopened tabs are unknown, not empty. Needs B-007 for the addon reading.

## B-423 Players met and group history

**Question:** "may Atlas store them at all, and if so is it off by default with a short fixed retention, and which exports and assistant tools must never see them?"

**Decision:** Off by default and opt-in per workspace. Fixed retention of 30 days. Names come only from the player's own groups. The data is never included in exports, snapshots or assistant and MCP tools.

**Reason:** names of other players are personal data about third parties.

**Build:** an opt-in setting, a 30-day purge, a delete control, and explicit exclusion from export, snapshot and MCP code paths with a spec that proves it. Needs B-007.

## B-442 Simulator export

**Question:** "which target formats do we support (the WoWSims text, a plain id list, or both)?"

**Decision:** Support both the WoWSims text and a plain item-id list.

**Reason:** the plain list works wherever the WoWSims format changes or is unverified.

**Build:** both exports from observed equipment with age; unreadable slots are left out and listed. Atlas makes no prediction.

## B-443 Ruleset scope

**Question:** "do the rulesets share auction houses and realms, or should Atlas keep one workspace scope per ruleset from the first import (a one-way choice for stored events)?"

**Decision:** One workspace scope per ruleset from the first import, keyed by realm and ruleset key. Auction prices and realms are never mixed across rulesets.

**Reason:** mixing separate economies would mislead, and the scope is cheapest to set before events are stored.

**Build:** a ruleset key on the workspace scope read from the client (no inference from a realm name), applied to Market, ledger and goals. Needs B-326 and B-007.

## B-453 Read-only snapshot

**Question:** "whether a file that can be forwarded may ever include [gold and ledger] by default."

**Decision:** Gold and ledger are never included by default. The player can include them per snapshot with an explicit toggle that is not remembered.

**Reason:** the file can be forwarded, so including them must be a deliberate act each time.

**Build:** the toggle off on every snapshot, with no stored preference.

## Consequences

The backlog rows are queued with "Decided (ADR 0250)". B-418 stays blocked on a file-layout question and B-439 is unchanged. Rows that need a real client keep their B-007 dependency.
