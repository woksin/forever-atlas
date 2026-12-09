# AltStable raid lockouts

**Source shape verified; live Forever client not verified.** Reference: [Spotnick2/AltStable at `f8a08226e1e5988daf1669a040191b4dcb4ac061`](https://github.com/Spotnick2/AltStable/tree/f8a08226e1e5988daf1669a040191b4dcb4ac061), MIT per the pinned `LICENSE`. `AltStable.toc` declares `AltStableDB`; `Core.lua` (`ScanSavedInstances`) and `Scanner.lua` verify the fields below. No executable source is used or redistributed.

In **Settings → Import**, select the original game account's `WTF/Account/<account>/SavedVariables/AltStable.lua` after the game has saved it. Choose a UUID as the opaque token for this account, reuse it for later files, and review before confirming. A content hash and token identify a batch; the character key is derived from the upstream character GUID. This adapter has no connector integration.

- Import only `AltStableDB[guid]` records marked `scannedHere = true`, with `name`, `lastUpdate`, and at least one supported lockout. A peer's account label is not proof of ownership. `lastUpdate` is the character observation time, not the lockout observation time.
- Read `si_<instance name>@<difficulty ID>` values formatted `expiresAt|progress|total|maxPlayers|difficultyName`. `expiresAt` is epoch seconds rounded to the minute by AltStable. Only the saved status, name, nonzero difficulty ID, optional label, and reset date are imported. A record means locked **or** extended; the extension flag is unknown. The lockout list remains partial.
- Do not ingest `si_boss_` masks, synced records without local provenance, config, gold, or any other columns. The source commit explicitly defers cap entry capture; there is no verified layout for AltStable instance entries and no cap estimate for this source.

The file does not carry an authoritative adapter schema version; only the verified field layout is recognized. See [ADR 0103](../decisions/0103-instance-entry-import-and-estimates.md).
