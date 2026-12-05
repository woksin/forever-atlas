# Nova Instance Tracker

**Source shape verified; live Forever client not verified.** Read-only adapter for Venomisto's [Nova Instance Tracker](https://addons.wago.io/addons/nova-instance-tracker). Pinned to its upstream Forever **release 2.38** ([Wago release `jQl9v1od`](https://addons.wago.io/download/jQl9v1od), ZIP SHA-256 `e07792cf7f36cb372557784edeac3c024f580d8edad92d200b70e4906fe454e8`). No upstream VCS commit or licence was verified: Wago does not link to a source repository or licence, and the author's TOC and archived sources do not establish a licence for the addon itself. Reference only; no Nova code or assets are copied, bundled, or executed. See [ADR 0101](../decisions/0101-instance-entry-import-and-estimates.md).

1. Let WoW write the file by logging out or reloading normally. In **Settings → Import**, select `WTF/Account/<account>/SavedVariables/NovaInstanceTracker.lua`. Use the original game account's file, not a combined or hand-edited copy.
2. Generate an opaque account token once. Reuse that UUID on future imports from this account and use a different UUID for other game accounts. Review and confirm; no connector discovery or upload of Nova files is enabled.
3. Agenda shows partial lockouts and an account estimate labelled **Nova Instance Tracker**. Sources are not linked by name. If you also import entries from another addon for this account, choose one estimate; don't add them together.

## SavedVariables layout

`NovaInstanceTracker.toc` declares account-wide `NITdatabase`. `OnInitialize` in `NovaInstanceTracker.lua` opens it with AceDB; `buildDatabase` and `checkNewVersion` in `Modules/Options.lua` write `global[bucket]` and the numeric `global.versions[2.38]` marker. A missing or different version marker fails preview (including a file never saved with that release). Buckets are upstream keys, not asserted realm names or rulesets.

| Source (`Modules/Data.lua`) | Canonical fields |
| --- | --- |
| `enteredInstance`: `global[bucket].instances[]` | `playerName` is the character key within the bucket. Read `type` only for `party`/`raid`, and skip `isPvp`. Read `instanceName`, `instanceID`, `difficultyID` and `enteredTime` (epoch seconds from `GetServerTime`). No separate client UTC clock or difficulty label is stored per entry; both stay unknown. |
| `recordCharacterData`: `global[bucket].myChars[character].time` | Character observation timestamp, **not** the lockout scan time. A character with entries but no character stamp uses the newest verified entry for its character observation. |
| `recordLockoutData`: `global[bucket].myChars[character].savedInstances[id]` | `name`, `difficultyName`, `locked`, `resetTime` (already absolute); the key is not a map ID. Rows can also represent Nova's own encounter-derived saves. No inferred difficulty ID, scan time, extension, or raid classification. |

The adapter does not read boss details, trades, gold, names of other group members, `leftTime`, or the addon’s own cap calculations. Raw content is not added to the audit log or event history. A content hash plus account token identifies the batch; the opaque character key uses the bucket and player; record keys use entry time, type, instance identity and difficulty. Array order and later exit-time changes do not create entries. Two otherwise identical visits in the same second cannot be distinguished. Each character retains at most 200 entries in its imported history.
