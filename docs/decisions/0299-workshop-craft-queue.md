# ADR 0299: Derive the craft queue from a saved production revision

Status: Accepted, unverified (B-500).

## Decision

The Workshop saved-plan detail shows the craft steps in saved dependency order (intermediates before finals) with each assigned crafter. Checking a craft uses the existing revision-scoped production-plan step command. There is no independent queue to create, clear, export in backups, or replay; recomputing starts a new revision and clears the saved progress by the existing rules. Unchecking a step removes its mark.

Per-step reagents use the revision's recorded inputs. The app allocates freshly observed bags to unchecked steps in order, without double-counting and conservatively respecting workspace reserves. Bank, stale stock, eligible mailbox stock and other characters' bags/banks are hints, not transfer promises. A gap is not a shopping quantity: it may come from an earlier craft or a location that has not been observed. The queue links to the saved shopping export. Old revisions without per-step inputs show unknown materials.

The saved craft step now carries optional observed output ID and minimum batch units. Old snapshots and fixture recipes do not get guessed output IDs. The field is optional in plan events and backups, and validated on restore. Missing output evidence never prevents manual app check-off.

## Local addon handoff

Download private `craft-queue.json` from an active plan revision for one assigned, imported character. At most 128 unchecked rows; the export expires after six hours. Configure `craftQueueInputRoot` and the matching `craftQueueScope` (workspace, account alias, character key, build, market `craft-queue`). Run `write-craft-queue --from craft-queue.json` in the Connector. It validates the data and writes `Generated/CraftQueue.lua` in the selected addon directory. The local cache refresh also accepts the `craft-queue` dataset. Workspace erasure removes its matching file and scope; addon release packaging accepts only the empty shipped stub.

Reload the UI manually and open **Craft Queue** before crafting. The addon checks matching account, character, build, schema and timestamps. Its checklist estimates progress from new bag output, starting with the first count read (copies already in the bag do not count). A repeated output ID advances one batch per qualifying increase. Items bought, looted or moved can look like crafted output; outputs consumed between observations can be missed. Rows with unknown output are manual in the app only. Progress in the addon is session-local, read-only and never reconciles with app checkboxes. Export and reload for a different crafter; one cache file is active at a time. No crafting or protected tradeskill API is used.

## Verification

The code and release/cleanup wiring are present. App and Connector builds, Lua packaging checks, and live behavior on WoW Forever are unverified.
