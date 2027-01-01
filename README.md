# Forever Atlas

**A companion for World of Warcraft: Forever that runs on your own computer.** A small addon records what your characters see. The app turns that into a plan for the evening, a view of your gold, leveling splits and fair loot decisions for your group.

No cloud account, no game login, no automation. AI features are optional and off by default.

![Today: a ranked plan for the evening, with the evidence behind each suggestion](docs/screenshots/today.png)

> **Developer preview.** CI builds the app and runs its specs on every change, but nothing has been verified in a live Forever client yet. The bundled item, market and quest data is invented sample data. See [what works and what doesn't](docs/user/limitations.md).

## What it does for you

| You want to… | Forever Atlas gives you |
| --- | --- |
| Know what to do tonight | **Today** ranks activities by your goals and available time, and shows why. **Agenda** tracks cooldowns, lockouts and expiring mail across your alts. |
| Keep track of your alts | One roster with gear, bags, bank, professions, quests and reputations. Data you haven't collected shows as unknown, never as zero. |
| See how your gear changed | **Gear history** steps through your equipment readings and shows what you equipped, removed or swapped since the previous one. |
| Level faster | Played time per level, **level splits** against your own earlier characters or a friend, and a leveling route with your pace. |
| Make gold | Prices from your own scans, craft-or-buy, sell-or-keep, deals, your auctions, and a **Gold Coach**. |
| Farm smarter | Session journal with gold per active hour, loot log, drop attempts and TomTom waypoint export. |
| Share loot fairly | **Group splits** for sold loot, agreed **loot rules**, and a **loot council** board that puts everyone's evidence side by side. |
| Look back | A weekly **Recap**, **Atlas Wrapped** cards for each finished month, a wrap-up of each raid night, and **time capsules**: notes to your future self that open on a date or at a level. |

## A closer look

### Your characters and gear

| | |
| --- | --- |
| ![Roster of demo characters](docs/screenshots/characters.png) | ![Gear page for one demo character](docs/screenshots/character-gear.png) |

### Leveling and professions

| | |
| --- | --- |
| ![Progression: suggested next steps for a demo character](docs/screenshots/progression.png) | ![Professions and recipes for demo characters](docs/screenshots/professions.png) |

How fast was that run, and where did the time go? Dungeon splits compare your own runs boss by boss.

![Dungeon splits: invented runs of two dungeons compared with the best one](docs/screenshots/dungeon-splits.png)

### Gold, market and crafting

| | |
| --- | --- |
| ![Market screener with sample prices](docs/screenshots/market.png) | ![One item: its price first, then the details and price history](docs/screenshots/market-item.png) |
| ![Workshop comparing crafting with buying](docs/screenshots/workshop.png) | ![Ledger with recorded gold in and out](docs/screenshots/ledger.png) |

Higher or lower turns your own scans into a quick guessing game.

![Higher or lower: guess which of two items had the higher asking price, shown with invented prices](docs/screenshots/price-game.png)

Guess the date does the same with a character's journey: which of two moments came first?

![Guess the date: two moments from an invented journey with their dates shown](docs/screenshots/guess-the-date.png)

Hunting a rare drop? A hundred imagined hunters show how your luck compares. The chance is your own estimate; Atlas ships no drop rates.

![Drop attempts: a hundred hunters with 100 attempts each, 63 of whom would have seen the item](docs/screenshots/hundred-hunters.png)

Farm it yourself, or buy it? Farm or buy compares the two from your own numbers, and gives the price where they cost the same.

<img src="docs/screenshots/farm-or-buy.png" alt="Farm or buy: with invented numbers, farming five items beats earning the gold to buy them" width="560">

### Groups and raids

One player sells the dungeon loot: who is owed what? A weapon is best in slot for one raider but a far bigger upgrade for another: who should get it? The council board shows each candidate's own ranking of the item, the size of the upgrade, what they wear now, recent wins and attendance, sorted by the rules your group agreed on beforehand. Below the table, each agreed criterion names who leads on it, so you can see when they point to different people. If someone gives up an item they wanted, note it on the award, and the board remembers it for 12 weeks. There is no hidden score, and your group makes the decision.

| | |
| --- | --- |
| ![Loot council board with invented candidates](docs/screenshots/council.png) | ![Group splits for sold loot](docs/screenshots/group-splits.png) |
| ![Loot rules a group has agreed on](docs/screenshots/loot-rules.png) | ![Raid preparation checklist](docs/screenshots/raid-prep.png) |

Groups opens on the next raid: is a night chosen, what is still missing, who has a current loot profile and which splits are open.

<img src="docs/screenshots/next-raid.png" alt="Next raid: one line each for raid night, supplies, loot profiles and splits, with invented data" width="760">

Before the raid, a supply drive keeps one list of what the group needs, who promised what and what is still missing.

<img src="docs/screenshots/supply-drive.png" alt="Supply drive with invented members, one line covered and one still open" width="760">

Which night suits everyone? Note each member's answer once, and the page names the night that works for the most people.

<img src="docs/screenshots/pick-a-night.png" alt="Raid night poll with three dates and the answers of three invented members" width="760">

Two people equal for the same item? A fair draw gives an order from the names and one word said aloud, and anyone can repeat it to check.

<img src="docs/screenshots/fair-draw.png" alt="Fair draw: an order of invented names with a code everyone can compare" width="560">

You won your best item, and someone else needs it more right now? Keep or pass shows how long another one could take, from your own estimates, and has a friendly message ready for either answer.

<img src="docs/screenshots/keep-or-pass.png" alt="Keep or pass: the chance of winning another one after 4, 8 and 12 weeks, and a message for either answer" width="560">

Not agreed on a loot rule yet? Rehearse loot rules plays 100 made-up seasons under five rules, so the group can see who gets their top item and how long anyone waits before real loot is at stake.

<img src="docs/screenshots/loot-rehearsal.png" alt="Rehearse loot rules: bars that compare five rules over 100 made-up seasons" width="560">

Five players and four different dungeons on the list? Tonight's dungeon finds the runs that help most of you in the time you have, and writes the message for the group.

<img src="docs/screenshots/tonights-dungeon.png" alt="Tonight's dungeon: a plan with two runs for five invented players, and who gets something in each" width="560">

The raid starts at eight, and you still have to repair, travel and buff? Be ready on time counts back from the start and says when to log in.

<img src="docs/screenshots/be-ready.png" alt="Be ready on time: a log-in time and a time for each step before a raid" width="560">

It is getting late, and the group wants to go again? One more run? compares your last runs with the time you have left, and answers yes, maybe or no.

<img src="docs/screenshots/one-more-run.png" alt="One more run?: two of the last three runs would have fit, so the answer is maybe" width="560">

Someone asks you to craft a bag and brings half the cloth? Craft for a player adds up your materials, your time and a little extra, and says what to ask and what their offer leaves you.

<img src="docs/screenshots/craft-for-a-player.png" alt="Craft for a player: an asking price for a bag, its parts, and what the customer's offer leaves the crafter" width="560">

Who does what shares the raid jobs among the players you list, shows where you still need a player, and writes a message you can copy.

<img src="docs/screenshots/raid-jobs.png" alt="Who does what: five raid jobs shared among six invented players, by job and by player" width="560">

More players than places? Fair bench picks who sits out, starting with those who have done it least, and keeps the tanks and healers you need.

<img src="docs/screenshots/fair-bench.png" alt="Fair bench: two of eight invented players sit out, with a message and a list for next time" width="560">

Someone paid for the flasks, someone else for the repairs? Settle up shares the cost and says who sends how much gold to whom.

<img src="docs/screenshots/settle-up.png" alt="Settle up: four payments that settle what five invented players spent" width="560">

For the raid night itself there is bingo: everyone types the same word and gets their own card.

<img src="docs/screenshots/bingo.png" alt="Raid night bingo card with two completed lines, made for an invented player" width="560">

Loot rules and the council board are available in Norwegian Bokmål. See [sharing loot fairly](docs/user/group-loot.md).

### A note to your future self

Seal a private note until a date, or until a character reaches a level. While it is sealed, Forever Atlas shows only what it is waiting for.

![Time capsules: one opened note and two sealed ones](docs/screenshots/time-capsules.png)

When a month is over, Atlas Wrapped turns it into cards you can share.

![Atlas Wrapped: one month of an invented character as cards](docs/screenshots/saga.png)

### On your phone

<img src="docs/screenshots/today-mobile.png" alt="Today on a 390 pixel wide screen" width="280">

All characters and prices in the images are invented. The loot council, loot rules and time capsules need a real workspace, so those images use a made-up one instead of the built-in demo.

## How it works

```mermaid
flowchart LR
    Game[Game client] -->|you play| Addon[Forever Atlas addon]
    Addon -->|SavedVariables on logout or reload| File[(File on your disk)]
    File -->|you preview and import,<br/>or the Connector sends it| App[Local app]
    App --> Store[(Chronicle and SQLite)]
    Store --> Web[Web app in your browser]
    App -.->|optional: plans, prices, routes| Addon
```

- **The addon only observes.** It never clicks, buys, sells or sends input for you.
- **Your data stays with you.** Observations are stored as events on your machine, with backup and erasure built in. Treat SavedVariables as private: they contain character names.
- **Sharing is a choice.** Exports such as a loot profile show you what leaves the app first.

The backend is .NET with [Cratis](https://www.cratis.io) Arc and Chronicle, the frontend is React with Cratis Components, and the addon is Lua. More in the [engineering baseline](docs/engineering/cratis-baseline.md) and [architecture decisions](docs/decisions/).

## Try it in the demo workspace

You need the .NET 11 SDK, Docker (running) and Node.js 24 with Corepack. You don't need the game.

```bash
git clone https://github.com/woksin/forever-atlas.git
cd forever-atlas
corepack enable
(cd ForeverAtlas && yarn install --immutable && yarn build)
dotnet run --project ForeverAtlas.Composition
```

Open `http://localhost:5000`, go to **Settings** and select **Load demo workspace**. The terminal also prints a link to the Aspire dashboard with logs and traces.

Your data is in two places: Chronicle's databases are in a Docker volume named after this checkout, and `chronicle-data/` holds the app's own files. Back up both, and avoid `docker volume prune -a`, which can delete the volume. If you ran an earlier version from source, see [earlier data in the source run](docs/operations/troubleshooting.md#earlier-data-in-the-source-run).

The app host uses the Chronicle development container, so run it on a machine you trust. If the local HTTPS certificate isn't trusted, follow the .NET development certificate setup for your platform.

## Use it with your characters

1. Extract `ForeverAtlas-<version>.zip` into `Interface/AddOns`, so that `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc` exists. The addon isn't on CurseForge.
2. Enable it in the client, log in and check `/fatlas status`.
3. Run `/fatlas export`, then log out or `/reload` so the game writes the file.
4. Import the file in the app. You see a preview before anything is stored.

See [getting started](docs/user/getting-started.md) and the [addon guide](docs/user/addon.md).

## Documentation

| For players | For contributors and operators |
| --- | --- |
| [User guide](docs/user/README.md) | [Contributing and verification](CONTRIBUTING.md) |
| [Feature tour](docs/user/features.md) | [Implementation status](docs/STATUS.md) |
| [Sharing loot fairly](docs/user/group-loot.md) | [Operations](docs/operations/README.md) |
| [Privacy](docs/user/privacy.md) | [Addon file format](docs/integrations/addon-savedvariables-v1.md) |
| [Known limitations](docs/user/limitations.md) | [Security policy](SECURITY.md) |
| [Troubleshooting](docs/user/troubleshooting.md) | [Product specification](docs/product/MASTER_SPEC.md) |

## License

[MIT](LICENSE), for both the app and the [addon](addon/ForeverAtlas/LICENSE). Forever Atlas is a fan project and is not affiliated with or endorsed by Blizzard Entertainment.
