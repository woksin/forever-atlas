# ADR 0255: Guild bank reference and Hardcore facts

**Status:** Accepted

## Context

[ADR 0250](0250-product-owner-decisions-batch.md) resolves B-422 and B-416. Guild stock is shared and may change without the player seeing it. A client reading about Hardcore is not proof that a player follows any particular rules or qualifies for anything.

## Decision

- Inventory shows **Guild bank (reference)** separately from personal inventory. The addon records only the visible, selected tab after a guild bank slot notification; it never queries other tabs. A tab that was not observed is unknown, not empty. Each retained tab names the observing character and shows its own observation age.
- The addon stores the guild and tab names as plain text and records only item IDs, slot indexes, counts and observation times. It does not collect guild money, logs, roster or any other member's data. Per character, the latest observed guild is shown and same-guild tabs update independently by date. The guild name is a label, not a cross-character or cross-realm guild ID.
- Guild bank data has a separate event and read model. It never contributes to holdings, reservations, restock gaps, net worth or goals.
- The journey shows Hardcore facts: observed level, played time, retained client death log and the existing client probe's `hardcoreActive` flag when reported. A missing flag is unknown, not false; realm names and death records do not imply a flag. Atlas does not evaluate Hardcore rules, determine eligibility, retire characters, or change their participation in any feature.

## Consequences

The optional [`guildBank` v1 section](../integrations/addon-savedvariables-v1.md#guild-bank-reference) adds `guild-bank-tabs-observed` without changing the account export version. Workspace backups and merges carry these references and the existing `clientBuild` section when it contains a Hardcore flag; workspace deletion removes the reference projection. Existing death and played-time observations keep their current export and events. The MCP catalog is unchanged.

The addon capture is unverified in a live Forever client. Clients that do not expose the guild bank frame and readable slot notifications cannot supply tab evidence. Old observations can remain visible as dated reference even after guild membership or permissions change.
