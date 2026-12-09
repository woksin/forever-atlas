# 0040: Extend the addon without changing the v1 import contract

**Status:** Accepted for local development; release awaits Forever client validation.

The shipped importer recognizes only SavedVariables schema 1 and already warns about unknown fields. Changing that schema would couple addon releases to app upgrades. Keep the original importable fields and put new observations, the journal and sessions in optional v1 fields. Distinguish API availability from coverage. Use coalesced read-only events and manual session checkpoints rather than chat/combat logs or background auction/mail queries. Bag gains and purse changes are observations, not evidence of a sale or farm profit.

The companion cache is a separate literal with exact active account, character and build scope, a declared market and an expiry. Its trusted local writer is the code/data boundary because the game's TOC loader executes Lua. No advice payload changes the live game, the SavedVariables file, or any third-party addon's data. Old app versions keep their existing coverage; consuming the optional observations needs a later explicit importer change. All exposed APIs and coexistence assumptions still need real-client checks before release.
