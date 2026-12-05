# 0132 — Observe outgoing mail in the addon

**Status:** Implemented; client and end-to-end verification pending.

## Context

The addon can see the inbox and show a cached [manual mail plan](0126-alt-mail-routing-rules.md), but neither tells the app a player has actually sent something. A newer bag snapshot can show stock disappearing, not where it went. An alt does not produce new mailbox evidence just by logging in.

## Decision

- Read attachments, the addressed name/realm and the money/COD controls in the standard Blizzard compose button's `PreClick`. A secure post-hook of `SendMail` correlates that draft to the call; only `MAIL_SEND_SUCCESS` commits it. The addon does not send or change mail. Failed or unconfirmed attempts are not saved. No subjects, bodies or item links are retained. Text-only sends are not recorded.
- Keep up to 64 successful sends per sender for 30 days, with up to 12 attachment rows per send. Add optional `sections.outgoingMail` version 1 inside SavedVariables root schema 1 and portable account schema 1. Older imports still mean no observation, not no outgoing mail.
- Import `outgoing-mail-observed` on the sender's event stream and deduplicate by record ID. Inventory shows retained attachment quantities separately as **In mail to {recipient}**. The recipient resolves only when the observed address has one compatible roster match by name and realm. A strictly newer complete inbox observation for that recipient supersedes the transit indication; partial inboxes, login by itself and unresolved addresses do not. The indication is not proof of delivery, pickup or ownership.
- A successful send deducts known item quantities from a strictly older sender bag observation when composing mail routing and addon plan exports. Reduce unbound and then binding-unknown quantities, never bank or bound stock. A same-second snapshot is ambiguous; do not subtract from it twice. Other Inventory holdings and totals still report their own snapshots. Transit is never available stock.
- Workspace exports carry the retained history in the optional `OutgoingMail` member of the sender's `ExportedSections`, not as duplicate wrapper data. Workspace deletion removes the projection through the existing removal pattern. Workspace export does not add a backup of inbox or realm observations; after restoring into an empty workspace, retained rows may appear as unconfirmed again until those observations are reimported.

## Today and Agenda

- Today groups retained sends with items or attached money into one **Collect mail on {character}** suggestion per uniquely matched owned recipient. The suggestion reports item units, attached money, the latest send and the age of the last dated inbox observation (or that none is known). Attached money is not income or liquid gold.
- Today and Agenda stop surfacing a send after a strictly newer dated inbox observation, even a partial one. A same-second observation does not establish order; an undated or unknown inbox and a login alone do not supersede a send. This is a prompt to check the mailbox, not proof of delivery or collection. Inventory is unchanged and still requires a complete inbox observation.
- Agenda lists the recorded send time with return or expiry unknown. Inbox expiry is computed per inbox row from remaining days reported by the game, not from a verified fixed lifetime. The outgoing log’s 30-day retention is not an expiry estimate, deadline, calendar event or notification trigger.

## Unverified parts

Public [Classic-era FrameXML](https://github.com/Gethe/wow-ui-source/blob/classic_era/Interface/AddOns/Blizzard_UIPanels_Game/Classic/MailFrame.lua) shows the standard compose handler, attachment-return layout and success/failure events. No live Forever client was run. Compose frame presence, secure hook availability and `PreClick`/`PostClick`/`SendMail`/success ordering (especially around money/COD confirmations), attachment/copper return values (including `GetSendMailItemLink` as a fallback), and realm APIs and normalization on that client are unverified. A newer inbox can still predate delivery; superseding a row is a display heuristic, not identification of the same message. Calls are guarded and unreadable drafts are skipped rather than guessed. Custom compose flows or API sends without the standard button draft are out of scope. Return, expiry, delivery timing and per-message inbox IDs were not established, so expiry of the observation is not a game-state claim. No builds, tests, proxy generation or end-to-end export/import verification ran for this change.
