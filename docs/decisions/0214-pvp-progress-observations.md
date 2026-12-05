# ADR 0214: PvP progress uses dated client readings

**Status:** Accepted (client verification pending B-007)

B-424 adds one optional `pvpProgress` capture per character. The observer reads the game, not third-party addons or UI text. It reuses B-313's bounded named currency reader when direct balances are unavailable. A capture is partial and unverified. Missing fields stay unknown; an API that simply stops returning data is not a reading of zero.

The import keeps the latest capture intact. Progression compares alts and subtracts the captured rank points from the two bounds of a client-reported next-rank threshold. For the weekly cap it subtracts **weekly** rank points from the weekly bounds. Distances are floored at zero. If either input is missing, the distance is unknown. Equal bounds display one number. Atlas ships no thresholds, cap tables, currency IDs, rates or bonus calendar. A wallet balance limit is not evidence of a weekly rank cap.

The Agenda shows the same weekly evidence. An unverified client reset instant takes precedence for dating that capture; otherwise the B-016 regional schedule supplies an unverified estimate. After that boundary the previous week's cap distance is not described as current; with no reset information any distance is labeled as of capture only. The capture age remains visible. Following ADR 0172's row-link principle, the Agenda links a character back to its row in Progression; no inferred goal progress or suggestions are persisted.

A workspace may keep one optional, dated holiday-bonus-week note in Agenda. It is player-authored text, not evidence; neither its date nor text feeds any calculation. The note is not part of the addon export. Portable workspace backups carry the latest dated PvP capture per character and the optional note. Captures replay through account import; an older or equally dated capture does not replace a newer or equal reading. Merging a backup restores the note only when the destination has none.

B-007 must verify the candidate Forever PvP API, argument and return shapes, currency identity and units, event coverage, cap/threshold availability and the reset boundary. Unsupported readings remain absent; Atlas does not infer them from a legacy honor or rank bar.
