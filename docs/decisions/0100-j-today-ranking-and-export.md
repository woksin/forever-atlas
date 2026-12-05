# 0100 — Compute advice from local facts; record a plan only on request

**Status:** Accepted for track J.

Today composes the selected workspace’s module read models and price book. Missing prices do not become zero returns; unknown prerequisites stay visible for verification and cannot enter the plan. Fixture inputs, model duration and risk assumptions remain labelled. A duration override changes the time allowed for the same task, not its outcome.

`advisor-rank/1` scores confidence-adjusted gold and progress per hour with workspace weights, risk and playstyle preferences. Claims prevent repeated use of one cooldown or input stack (conservative: even a large stack can be used by only one proposed craft). Ranking ties end in ordinal activity key. The hero is the highest-ranked eligible Pareto-frontier choice. Five-minute slots use exact 0/1 selection through 24 unpinned options, then deterministic score density. Pinned activities may exceed time, never the cash reserve. Projected proceeds cannot fund the next step.

The live preview is not an outcome or a saved decision. Explicit **Regenerate** appends a plan and per-step recommendation facts, preserving timing, expected copper and the previous plan ID but not player-entered labels or raw price payloads. The preview signature and expiry indicate when a saved decision is out of date. Manual completion is not a ledger receipt.

## Connector handoff

POST `/api/today/export/recommendations` with a local JSON body `{ "workspaceId": "<uuid>", "characterId": "<uuid>", "marketKey": "<market>", "characterKey": "<exact local addon key>" }`. Do not log the request or dataset. A successful response is the schema-1 dataset itself (camel case, absent optional fields, `items` an object with decimal ID keys). A refusal yields HTTP 422 with reasons and no dataset. The connector converts item keys to numeric Lua keys and renders only allowlisted literal fields. No write or delivery acknowledgement is implied by fetching this response.

The importer retains a digest rather than the original character key. Compare the supplied key's SHA-256 prefix to that digest; never export the digest in its place. Take account token and build from the matched addon import. Omit account-wide inventory/route steps when the data cannot establish eligibility for this specific character. Market asks are not net proceeds, so `marketNetCopper` is omitted.
