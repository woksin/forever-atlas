# 0275 — AI gateway consent and egress

Status: Implemented, unverified (B-115, B-116). Extends [ADR 0080](0080-h-advisor-trust-boundaries.md).

## Provider gateway

Keep small, hand-written Ollama, OpenAI-compatible and Anthropic adapters: one non-streaming JSON completion, no tools. Microsoft.Extensions.AI and provider SDKs are deferred because their HTTP, retry and instrumentation defaults would have to be disabled and verified. The existing pinned-IP transport keeps its no-proxy, no-redirect, no-retry and no-telemetry guarantees. It reads headers before the body, consumes at most 48,000 body bytes and disables response draining. An unknown-length body that fills the cap is rejected. Local OpenAI-compatible servers (e.g. LM Studio or llama.cpp) have a distinct kind (4), only accept HTTP loopback, default to `http://127.0.0.1:1234` and do not accept a key. Existing provider kinds retain their meaning. Forever Atlas connects only over loopback for these providers; it cannot verify whether the local server forwards the request.

## Consent and egress

External sharing is off until explicitly allowed in Settings for the configured provider kind and host. The request must echo the kind, host and configuration revision from the displayed snapshot; a mismatch returns 409 without granting consent. `ai-external-sharing-consented` and `ai-external-sharing-revoked` are workspace facts. The former gets its timestamp from the event context. Changing provider kind or host clears consent. Preview and Ask return 428 without matching consent, before reading evidence or making a model request. Local providers do not require external consent. All providers still require the one-use, two-minute, workspace-bound per-question preview and confirmation.

Revoke and Disable run independently of Ask, but serialize with other settings writes. Before appending a stop event, the server invalidates that workspace's previews, signals cancellation to its active send, and rejects the old projected revision. Appending the stop event is not tied to the browser connection. If the append fails, sending stays blocked in this process and the stop can be retried. Cancellation cannot recall bytes already sent.

Provider input is an allow-list projection, not a serialization of MCP tool returns. Character IDs are replaced with preview-local `C1`, `C2`, … aliases. Names and activity titles are off unless `NamesAndText` is both allowed and selected. Today-plan observations are limited to the top five activities and citeable evidence metadata (`plan-N`, `plan-N-eM`). They include dates and fixed provenance categories, not rationale, risk prose, prices, costs, prerequisites, evidence details or links. The original source labels are shown locally; only short, plain labels that pass secret screening may also be sent with `NamesAndText`. Alias legends and Today links are browser-only. MCP market value filtering is unchanged.

Answers can cite only items in the preview. Unknown or missing citations, proposed actions, numeric claims, markup, links, controls, the per-request marker or a credential echo make the answer unsupported. The model is asked to use English or Norwegian Bokmål without numbers; the guard rejects digits, number words (including Bokmål compounds), and recognized amounts in answer, assumption and uncertainty prose. Even a matching number in prose would not validate its unit or context, so the UI renders exact quantities from deterministic evidence instead.

The UI reads provider token counts when present and refreshes the remaining request count from the server. A local SQLite counter atomically reserves one of 60 calls per workspace per UTC day before transport. The count survives restarts; admitted calls count even when the provider fails or the send is later cancelled. The short-window limit is unchanged. The budget file contains only workspace IDs, UTC dates and counts; there is no currency estimate.

## Credentials

Keys remain in the existing local ASP.NET Data Protection store and do not travel in events, logs or exports. Startup and workspace deletion trigger bounded sweeps for old, unreferenced credential files, allowing a ten-minute grace period for pending changes. There is no new dependency or manual storage migration.

## B-116 verification

| Surface | Spec coverage |
| --- | --- |
| MCP | Reflection coverage of registered tools, prompts and resources; foreign rows and IDs; disabled write proposals |
| Gateway | Loopback and Origin, workspace-bound previews and settings, consent snapshot matching, active cancellation and stale preview invalidation, per-workspace UTC budget, names and source labels off by default |
| Injection | Imported text is inert data; rejected model output including spelled-out amounts, secret-like source labels and positive/negative Today evidence citations |
| Credentials | Command, response, log, export and event surfaces; protected file and orphan retention |

No builds, specs or live provider calls were run. A valid citation does not prove an interpretation. The app cannot tell whether a local model daemon forwards data off-machine. Same-user processes can access the key ring on macOS/Linux and MCP clients can forward what they receive.
