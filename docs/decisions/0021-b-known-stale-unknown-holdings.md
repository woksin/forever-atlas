# ADR 0021: Holdings are known, stale or unknown, and unknown is never zero

**Status:** Accepted for M3.

## Context

The addon exports bags, bank and equipment per character, each with its own completeness and observation time. Mail, auction escrow, account storage and guild storage are not exported. Spec §11.4 forbids mixing unknown locations into totals.

## Decision

`Knowledge.Of` grades every section: unknown when it was never observed or is marked unknown, stale after seven days (the rule the account summary already uses), otherwise known. Totals keep known and stale quantities apart. A total is marked as a lower bound when any character's bags or bank are not complete. Equipped items are counted apart and are never transferable. Mail is listed as unknown with the reason, and is never counted. Currency with no observed amount is shown as Unknown.

## Consequences

Plans may use stale stock but say so. A transfer suggestion from a stale holding carries that state. Totals change meaning when the addon starts exporting mail: add the location, do not reinterpret old totals.
