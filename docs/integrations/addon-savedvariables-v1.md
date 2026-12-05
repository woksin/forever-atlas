# Forever Atlas addon SavedVariables v1

**Unverified in a live Forever client.** This is the data contract for manual import, not a live protocol. `/fatlas export` increments `exportGeneration` and stamps `exportedAt`. The game writes `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua` on logout or `/reload`; the addon cannot flush the file itself. Run the command again before importing a new observation batch.

## Example

```lua
ForeverAtlasDB = {
  schema = 1, addonVersion = "0.1.0", accountToken = "ac_58201d",
  deviceId = "fa-dev-7c2b8e", exportGeneration = 7,
  gameBuild = "1.x.y (12345)", exportedAt = 1764849600,
  characters = {
    ["Player-1234-00000001"] = {
      name = "Aelindra", class = "Mage", race = "Human", level = 60,
      faction = "Alliance", region = "Unknown", ruleset = "Unknown",
      observedAt = 1764849300,
      sections = {
        bags = { completeness = "complete", observedAt = 1764849300, items = {
          { itemId = 13463, location = "bag:0:1", quantity = 12 },
        } },
        bank = { completeness = "unknown" },
        equipment = { completeness = "complete", observedAt = 1764849300, slots = {
          { slot = 16, itemId = 19356 },
        } },
        professions = { completeness = "partial", observedAt = 1764849300, skills = {
          { professionKey = "alchemy", skill = 285, maxSkill = 300 },
        } },
        money = { completeness = "complete", observedAt = 1764849300, copper = 423000 },
      },
    },
  },
}
```

## Fields

| Scope | Contract |
| --- | --- |
| Root | `ForeverAtlasDB` is a literal table. `schema` must be the number `1`. `addonVersion` and `gameBuild` are source metadata. `accountToken` and `deviceId` are stable, locally generated identifiers, not credentials. `exportGeneration` is the integer generation counter. `exportedAt` is Unix seconds (UTC). |
| `characters` | Table keyed by a player GUID when available, otherwise a randomly generated, persisted per-character token. The fallback token is stored separately in the game's per-character SavedVariables; it is used as a key, not read as an extra import file. |
| Character | `name` and identity `observedAt`; `class`, `race`, `level` and `faction` may be absent. Missing or unknown `region` and `ruleset` normalize to `Unknown`. There is no realm inference or identity matching by character name. |
| `sections` | Optional `bags`, `bank`, `equipment`, `professions`, and `money` tables. Each present section has `completeness` (`unknown`, `partial`, or `complete`). `observedAt` is the section's own Unix timestamp; it can be absent when unknown. |
| `bags` / `bank` | `items` entries have integer `itemId`, string `location` (for example `bag:0:1` or `bank:-1:1`), and positive integer `quantity`. No item links or secret values. |
| `equipment` | `slots` entries have numeric `slot` and `itemId` only. |
| `professions` | `skills` entries have `professionKey`, numeric `skill`, and optional `maxSkill`. The addon reports this section as partial. |
| `money` | `copper` is a nonnegative integer when known; omitted or `nil` is unknown, not zero. |

Absence is not an explicit unknown observation, and neither means known empty. A never-observed bank is `{ completeness = "unknown" }`, without an `items` array or observation time. A completely observed, empty inventory has `items = {}`. The addon only reads the bank while open; previously observed data is a snapshot, not evidence that the bank is still current.

## v1 optional extension: `quests`, `reputation`, `attunements`

These three optional `sections` tables are read by the importer for Progression (M7). They do not change `schema`, which stays `1`. The addon does not export them yet; the importer accepts them when present. Each uses the same `completeness` and `observedAt` rules as the other sections, and absence emits nothing.

```lua
quests = { completeness = "partial", observedAt = 1764849300,
  completed = { 9910001, 9910002 }, active = { 9910003 } },
reputation = { completeness = "partial", observedAt = 1764849300, factions = {
  { factionId = 9920001, standing = 5, value = 1800, max = 6000 },
} },
attunements = { completeness = "partial", observedAt = 1764849300, attunements = {
  { key = "fixture-vault-key", state = "inProgress" },
} },
```

| Section | Contract |
| --- | --- |
| `quests` | `completed` and `active` are optional arrays of nonnegative integer quest IDs (game IDs), indexed from 1, at most 50,000 entries each. Anything else is rejected. An omitted array stays unknown, not empty. |
| `reputation` | `factions` entries have integer `factionId`, optional `standing` (the game's standing 1 to 8: Hated, Hostile, Unfriendly, Neutral, Friendly, Honored, Revered, Exalted), and optional `value` and `max` (progress inside the current standing). A missing or out-of-range `standing` normalizes to Unknown. |
| `attunements` | `attunements` entries have a string `key` and optional `state`: `complete`, `inProgress`, or anything else/absent as Unknown. |

Import emits one event per present section (`QuestStateObserved`, `ReputationObserved`, `AttunementStateObserved`).

## Import mapping and parser boundary

The normalizer reads `ForeverAtlasDB` and derives batch ID `addon:<deviceId>:<exportGeneration>`. It maps `accountToken` to the account alias and uses the first 32 hex characters of SHA-256 of the addon character key as the opaque source key. Unix timestamps convert to UTC. The importer ignores unknown keys and reports warnings; other schema numbers are rejected (`unsupported addon schema N; update Forever Atlas`).

The companion parses Lua as bounded literal data; it never executes it. Accepted values are strings, numbers, booleans, `nil`, and tables in top-level assignments. Function calls, concatenation, identifiers used as values, and duplicate top-level names are rejected. Limits include 16 MiB input, depth 32, strings up to 64 KiB, 500,000 entries total, 100,000 per table, and 64 characters per number literal. The addon does not read credentials, import data over the network, or store item links. Share only consented, redacted fixtures; character observations can still identify a player.
