# ADR 0252: Read-only HTML snapshot

## Context

[B-453](../product/BACKLOG.md) lets the player take their login plan away from the computer running Atlas, without pairing devices, hosting an Atlas server, or uploading a file. A file forwarded to another person must disclose less than the workspace itself. [ADR 0250](0250-product-owner-decisions-batch.md#b-453-read-only-snapshot) requires deliberate opt-in for each file containing gold and ledger figures.

## Decision

Today offers a download dialog with five independently selectable sections: Today (including roster, professions, gear and progression), Agenda, login route, saved shopping lists and raid prep. The read-only, same-origin snapshot endpoint assembles a narrow projection of the active workspace's current read models. It does not run commands or persist the file. The browser renders and downloads one HTML document with a localized export time, relative evidence ages and ranges. A missing observation timestamp is unknown, not the time of export. Restored plans still carry their original snapshot age. Ledger net, if included, covers only counted entries in the retained list and is labeled accordingly.

The separate “Include gold and ledger” checkbox starts off each time and is never stored. The server treats omission as false, excludes incidental amounts (e.g. prices, repair quotes and mailbox gold), and does not project the finance section unless requested. Workspace/account identifiers, import paths, internal links, unreviewed explanation prose and raw ledger descriptions are not exported. To preserve useful labels and notes without copying known account aliases and private path/token patterns, shareable free text passes through redaction before rendering. The dialog asks the player to review included names and text before sharing.

All dynamic content is HTML-encoded. Presentation is static, responsive HTML and inline CSS; there are no scripts, links, external assets, forms, or embedded workspace data blobs. A restrictive content security policy is defense in depth. Atlas never uploads the file, and opening it requires neither Atlas nor a network connection.

## Consequences

A snapshot is a point-in-time copy, not a synchronization, backup or import format. It cannot be recalled, refreshed remotely or used to change Atlas. Evidence is read from independent read models, not a transactionally consistent workspace checkpoint. Each row keeps its own evidence age, including an explicit unknown when needed.
