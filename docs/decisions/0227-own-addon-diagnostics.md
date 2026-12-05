# 0227 — Own addon install and observer diagnostics

Status: Implemented, unverified (B-451, B-452).

## Decision

- The Connector inspects only configured game roots and the approved AddOns install. It looks for the fixed Atlas folder and TOC, including one extra folder level, common Retail and Classic game folder names, and misplaced TOCs below account folders. A second SavedVariables file is not a second copy. Version differences come from TOC fields; no raw version, account or path from the install check is sent. `doctor` shows fix-it steps locally, while `addons --send` adds known issue codes to the existing workspace-specific inventory report. Only a detectable install with no account-level file yields the first-logout hint. The Connector does not fix the player's files and does not claim that the client loaded the addon. Inaccessible, unsafe or capped scans can be incomplete.
- Guard Atlas-owned capture callbacks, event handlers and capability probes in `pcall`. Existing safe reads still return unknown when an adapter handles an unavailable API. Discard the error object after classifying it into one of two fixed messages; truncating alone could reveal a character or realm, an API argument, an account path or a traceback. Before identification, maintain a bounded in-memory queue rather than guess a character. Store only the ledger snapshot with observer ID, count, first/last time and optional numeric last-failure versions. Use existing reset, cleanup and section budget controls.
- An optional character observation event projects the newest bounded ledger. Do not add counts from repeated files, infer failures from absence, or change data completeness. Data coverage calls out the matching observer on a missing or older capture, the inbox lists recorded failures, and the redacted support bundle labels characters without using their names, IDs or account aliases. Portable export, restore and merge include the ledger with its character, but not a report about the local install. No MCP catalog or addon cache changes.

## Verification outstanding

Check the synthetic install cases (including links, account scan caps and paths inaccessible to the Connector), generated Arc bindings, and import/replay and portable restore. Exercise two observers in one capture cycle with one Lua failure, a restricted-value error, early identity failure, and logout after an event failure. Verify that only fixed evidence appears in SavedVariables and the support bundle. Live-client behavior, including which folder and TOC WoW actually selects, remains unverified.
