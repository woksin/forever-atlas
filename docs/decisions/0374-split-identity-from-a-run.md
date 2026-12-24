# ADR 0374: A split started from a run takes its identity from the run

Status: Implemented (B-642).

## Context

A split started by hand gets a new ID, so a retry after a lost reply makes a second split. Nothing links a split to a run.

## Decision

- The ID of a split started from a run is derived from the workspace and the run ID. The character is left out, so linking characters later does not change it.
- There is one split per run from the run list. Starting again answers with the existing split and appends nothing. A deliberate second split is made with the manual form.
- No event type records the link. The list recognises a used run by finding the derived ID in the workspace split index.

## Consequences

The derivation is persisted identity: changing it would let an already used run make a second split. Restoring a backup gives splits new IDs, so a restored split is not recognised as started from its run. Splits typed by hand are not recognised either.
