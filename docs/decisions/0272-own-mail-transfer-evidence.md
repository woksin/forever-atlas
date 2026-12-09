# 0272. Verify own-character transfers at mail pickup

Status: Accepted; implementation is unverified on the Forever client. Supersedes the B-466 decision in [ADR 0270](0270-own-transfers-and-ledger-csv.md); its CSV decision still applies.

## Decision

- Keep an account-wide SavedVariables roster populated only when the addon observes a character login. Resolve the send address to one roster character by name and realm before saving; unknown or ambiguous recipients are discarded, not hashed. Drop legacy sent-mail rows on upgrade because they were saved without this check. The server does not import the login roster.
- A successful own-character send is pending. Complete it only when the receiving character takes all the money and items from a uniquely matching inbox message. Match the own sender, recipient, attached copper and item quantities; a return, deletion, COD charge, ambiguous match or an unconfirmed pickup cannot complete it. An unmatched send expires after 30 days and cannot produce a completed transfer. An open mail window or purse delta (B-412) alone proves neither ownership nor pickup.
- Append `own-mail-transfer-completed` on a stable transfer stream. Keep existing event schemas unchanged. Ledger shows the debit and credit as internal transfer lines, excluded from income and expense. B-467 CSV uses the same status and omits names. A full workspace backup preserves both character references and the receipt; restore remaps both references. Pending sends never become completed transfers through backup or restore. Verification is based on the addon’s observations, not an authenticated game-server receipt.

Trades, speculative matches, and automatic reclassification of existing manual entries are out of scope.
