# 0275 — AI gateway consent and egress

Status: Implemented, unverified (B-115, B-116). Extends [ADR 0080](0080-h-advisor-trust-boundaries.md).

## Provider gateway

Keep small, hand-written Ollama, OpenAI-compatible and Anthropic adapters: one non-streaming JSON completion, no tools. Microsoft.Extensions.AI and provider SDKs are deferred because their HTTP, retry and instrumentation defaults would have to be disabled and verified. The existing pinned-IP transport keeps its no-proxy, no-redirect, no-retry and no-telemetry guarantees. Local OpenAI-compatible servers (e.g. LM Studio or llama.cpp) have a distinct kind (4), only accept HTTP loopback, default to `http://127.0.0.1:1234` and do not accept a key. Existing provider kinds retain their meaning.

## Consent and egress

External sharing is off until explicitly allowed in Settings for the configured provider kind and host. `ai-external-sharing-consented` and `ai-external-sharing-revoked` are workspace facts. The former gets its timestamp from the event context. Revocation changes the revision and invalidates pending previews; changing provider kind or host clears consent. Preview and Ask return 428 without matching consent, before reading evidence or making a model request. Local providers do not require external consent. All providers still require the one-use, two-minute, workspace-bound per-question preview and confirmation.

Provider input is an allow-list projection, not a serialization of MCP tool returns. Character IDs are replaced with preview-local `C1`, `C2`, … aliases. Names and activity titles are off unless `NamesAndText` is both allowed and selected. Egress labels have length limits and no control or format characters. Alias legends and Today links are browser-only. Today-plan observations are limited to the top five activities and citeable evidence metadata (`plan-N`, `plan-N-eM`). They include dates and source labels, not rationale, risk prose, prices, costs, prerequisites, evidence details or links. MCP market value filtering is unchanged.

Answers can cite only items in the preview. Unknown or missing citations, proposed actions, numbers in prose, markup, links, controls, the per-request marker or a credential echo make the answer unsupported. Exact values belong in deterministic evidence. The UI reports provider token counts when present and remaining requests in the process-wide 60-request daily window, not a currency estimate.

## Credentials

Keys remain in the existing local ASP.NET Data Protection store and do not travel in events, logs or exports. Startup and workspace deletion trigger bounded sweeps for old, unreferenced credential files, allowing a ten-minute grace period for pending changes. There is no new dependency or manual storage migration.

## B-116 verification

| Surface | Spec coverage |
| --- | --- |
| MCP | Reflection coverage of registered tools, prompts and resources; foreign rows and IDs; disabled write proposals |
| Gateway | Loopback and Origin, workspace-bound previews and settings, consent and revocation, names off by default |
| Injection | Imported text is inert data; rejected model output and positive/negative Today evidence citations |
| Credentials | Command, response, log, export and event surfaces; protected file and orphan retention |

No builds, specs or live provider calls were run. A valid citation does not prove an interpretation. The app cannot tell whether a local model daemon forwards data off-machine. Same-user processes can access the key ring on macOS/Linux and MCP clients can forward what they receive.
