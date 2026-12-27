# Send to game

Shows the `Connector play` command for one character, with a copy button. The app runs nothing and writes no files.

- `playCommand.ts` makes the command. The code for a shared name must match `PlayCaches.CodeOf` in the Connector: the first six hex digits of the character id.
- Names come from an imported file. A name with characters a shell could act on gives no command, and the panel is left out.
- Not shown for demo or retired characters. The Connector refuses demo workspaces.
