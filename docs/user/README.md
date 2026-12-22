# Forever Atlas user guide

Forever Atlas is a local companion for World of Warcraft: Forever. It reads snapshots that the optional in-game addon writes to your SavedVariables, and it shows rosters, inventory, prices, plans and reminders in a web app on your own machine. No cloud account, Blizzard login or AI service is required.

> **Status: developer preview.** CI builds the app and runs its specs on every change, but nothing has been verified in a live Forever client, and bundled catalog and market data is invented. Read [known limitations](limitations.md) before relying on any number. See also [docs/STATUS.md](../STATUS.md).

## Pages

| Page | Read it to |
| --- | --- |
| [Getting started](getting-started.md) | Run the app, try the demo, install the addon, run your first import |
| [Self-hosting](self-hosting.md) | Run the Compose bundle, keep your data between starts, and opt in to paired LAN access |
| [Feature tour](features.md) | Learn what each area of the app does and what it never claims |
| [Sharing loot fairly](group-loot.md) | Use group splits, loot rules and the loot council |
| [Addon guide](addon.md) | Use the in-game panels, slash commands and understand SavedVariables size limits |
| [Privacy](privacy.md) | See what is stored, what stays on your machine, AI consent, export and deletion |
| [Known limitations](limitations.md) | Know what is unverified, blocked or partial |
| [Troubleshooting and FAQ](troubleshooting.md) | Fix common problems |

A static [release site](../../website/index.html) (not deployed) presents the same material with a features overview, install guide, privacy, limitations and FAQ.

Operator-level guides (Docker bundle, certificates, upgrades, release process) live in [docs/operations](../operations/README.md).

## Three ideas to keep in mind

- **Snapshots, not live data.** The app shows what the addon last observed and the client last saved. Data is as old as your last logout or `/reload` plus your last import.
- **Unknown is not empty.** If a section was never observed (for example the bank), the app shows it as unknown. Totals that include unknown parts are marked as lower bounds.
- **Demo and fixture data are labelled.** The demo workspace and the built-in catalogs are synthetic. They carry "demo", "fixture" or "sample data" labels. Fixture prices and catalogs are invented and do not describe the real game.
