# Loot rules and decisions

Versions take effect at their agreement time. A replacement supersedes the previous version; retiring it does not reactivate an older one. The award date, not the date the log is written, selects its version. MS+1 counts non-voided wins for the active version since Monday at 00:00 UTC or for the selected raid, depending on the agreement. Raid identity is independent of its editable label.

ADR 0360 keeps member labels local. The award reason and raid label are also free text, so both stay in a separate per-workspace SQLite file with secure deletion. Only opaque ids and typed terms appear in Chronicle. Copy rules uses an allowlist of terms; it does not include agreement metadata or the log. The backup section restores the rules and awards but cannot restore reasons or raid labels. Imported member ids keep their historical associations and display as forgotten rather than binding to a local member. Loot rules and decisions are not merged into existing history.

An imported award has no clause until someone sets one. `AwardClassification` decides which clause fits an award, for both the preview and the confirming command. The award keeps the version it got on import, so its MS+1 counter does not change. The backup keeps the clause on the award and restores it with a `LootAwardsClassified` event after the import event.
