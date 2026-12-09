# 0207 — Compare hourly and daily instance-entry cap estimates

**Status:** Accepted for B-427. Amends [ADR 0103](0103-instance-entry-import-and-estimates.md) and the account-entry summary in [ADR 0176](0176-lockout-matrix-from-observations.md). Not verified against a live Forever client (B-007).

Show the counts of recorded entries in the rolling past hour and past 24 hours, ending at the time of the estimate. For each imported account and source, evaluate the same log against both published reports:

| Unverified default source | Per hour | Per day |
| --- | ---: | ---: |
| [Alts Forever README](https://github.com/KadmaiDev/AltsForever/blob/21735c9fa6f7463d38864c19f980a8fa17f1706e/README.md) | 10 | Not reported |
| [Nova Instance Tracker fan-site description](https://wowforeveraddons.com/category/utility) | 5 | 30 |

The Nova daily figure is evaluated as a rolling 24-hour window for comparison; neither the window mechanism nor scope is confirmed. A missing limit is not evidence that the game has none. If the player sets an hourly or daily limit (1–100 for each), show a separate calculation for the windows they set; it does not replace the published defaults. The workspace preference applies to every account estimate independently and to the separate manual workspace log.

For each scenario take the later of the times at which its applicable windows fall below the limit. Show the earliest and latest of those scenario times, allowing “now” as an endpoint and showing equal ends once. Keep the result unknown if the log has no dated evidence within the last hour. Future-dated captures do not count toward freshness. Recent or low counts do not guarantee entry: imports can be partial, bounded, or include re-entry. Never sum logs across imported sources or mix manual entries into them. The matrix estimate is scoped to the characters in the matrix. Always label the rule and estimate unverified; this is a check in game, not eligibility or a forecast for a planned raid.

Retain `InstanceEntryCapSet` unchanged for hourly settings and add `InstanceEntryDailyCapSet` on the same workspace tracker stream. A missing daily setting needs no migration. Keep counts, estimated times and source defaults derived at read time. No capture format changes, game warnings, or automatic actions.
