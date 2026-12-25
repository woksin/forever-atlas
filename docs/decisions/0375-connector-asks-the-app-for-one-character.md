# ADR 0375: The Connector asks the app for one character's advice

Status: Implemented (B-646).

## Context

Getting advice into the game took an export, a copied scope and a write command for each file. The app is a web page and cannot write to the addon folder. The Connector can, and it already talks to the local app.

## Decision

- `Connector play <name>` downloads the exports and writes the files. The app gets no new endpoint and no button that claims to write files.
- One character at a time. Every generated file has one scope, so several characters would need a new file contract.
- Five files first: goals, targets, tooltip prices, farm pace and level splits. They need no choices from the player.
- The player starts it. Repeating it during sync is opt-in through `playCharacter`, on the interval only. The same files cannot also come from `cacheRefreshInputs`.
- The Connector derives the character ID from the player's own `ForeverAtlas.lua`, as the import does. It never matches names against the app and never prints the character key.
- For a character linked to another, it asks for the kept character with the played character's own key. The app compares the key and refuses if it is not the one it saw last.

## Consequences

- Playing another character replaces the previous character's files.
- A linked character can be refused until the latest addon data is imported.
- The ID derivation exists in two projects. A specification compares them.
