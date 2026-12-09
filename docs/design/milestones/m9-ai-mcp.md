# M9 - AI advisor and application MCP

Design for MASTER_SPEC §16 (AI architecture, provider gateway, grounded advice, MCP capability catalog), with §17 privacy and the A19/A20 criteria. Status: design; the local advisor, loopback MCP and B-303 proposal slice are implemented pending integration verification.

The app must work identically with AI off. AI explains and synthesizes deterministic results; it does not compute prices, eligibility or drop rates and it cannot act.

There are two separate things, and they must not be mixed:

- Product AI: the in-app advisor and the application MCP server (this document).
- Developer tooling: the Cratis AI profiles and Chronicle MCP for coding agents and operators. Chronicle MCP is never the player data API and the raw event store or admin tools are never exposed to an AI client.

## Scope

1. Provider gateway with per-task provider selection, budgets and redaction; local model mode.
2. Data-sharing consent and a preview before any cloud call.
3. Evidence-grounded advisor chat with structured output validated server-side.
4. Application MCP server, read-only by default, with a versioned catalog and a workspace opt-in for two proposal-only tools.
5. Prompt-injection and cross-workspace safeguards with tests.
6. Conversation storage with retention and deletion.

Out of scope: direct MCP writes, any in-game action, arbitrary web access, SQL, file or shell tools, remote MCP over the internet by default.

## User journeys

| Journey | Outcome |
| --- | --- |
| Turn AI on | Settings > AI: pick a provider (OpenAI, Anthropic, Gemini, Ollama, LM Studio, compatible endpoint) or none. Enter a key; it is stored in the OS keystore or server secret store, never in browser storage, events, logs or the addon. App shows what data classes would be shared per task and asks for consent. |
| Local model only | Choosing a local endpoint means no data leaves the machine; the UI states the endpoint host. A non-local host requires the cloud consent flow. |
| Ask the advisor | "What should I do with 60 minutes?" The advisor calls deterministic tools, answers with evidence ids. The answer shows linked evidence drawers (M5). Unsupported claims are shown as unknown. |
| Approve a suggested action | Advisor proposes "add item X to watchlist". The proposal appears as a card; the user clicks Approve, which runs the ordinary Arc command. The advisor itself holds no write tool. |
| Connect an external client over MCP | Settings > AI > MCP: create a client credential with scopes (which tool groups, which workspace, which characters), see connection instructions, revoke at any time. |
| Review what AI saw | Activity log shows tool calls by name, timestamp, result sizes; no content. Conversations can be exported or deleted. |

## Event model

Conversations and prompts are not stored in the immutable event store. They live in a deletable store (conversation DB) with user-controlled retention. Events keep configuration and audit facts only.

### Events

| Event | Event source | Payload |
| --- | --- | --- |
| `AiProviderConfigured` | `ProviderId` | `WorkspaceId`, provider kind, endpoint host (not full URL if it contains credentials), locality class (`Local`, `Cloud`), model name, secret reference id (not the secret) |
| `AiProviderRemoved` | `ProviderId` | removed-at |
| `AiTaskRoutingSet` | `WorkspaceId` | per-task (`Chat`, `Explain`, `ContentExtraction`) provider id, token and cost budget |
| `AiDataSharingConsented` | `ConsentId` | `WorkspaceId`, provider id, data classes allowed, preview hash shown, `ConsentedAt` |
| `AiDataSharingRevoked` | `ConsentId` | `RevokedAt` |
| `McpClientAuthorized` | `McpClientId` | `WorkspaceId`, client label, tool groups, character scope, transport (`Stdio`, `LoopbackHttp`, `RemoteHttp`), expiry, secret reference id |
| `McpClientRevoked` | `McpClientId` | `RevokedAt` |
| `McpToolInvoked` | `McpClientId` | tool name, catalog version, input hash, result item count, outcome enum (`Ok`, `Denied`, `Invalid`, `TooLarge`, `Error`), duration. No arguments or results. |
| `AdvisorAnswerRecorded` | `ConversationId` | evidence ids resolved and discarded counts, tool names, model name, `ModelVersion`; no text |
| `AdvisorActionProposed` | `ProposalId` | proposed command name, parameters hash, conversation reference |
| `AdvisorActionApproved` / `AdvisorActionRejected` | `ProposalId` | decision time (the approved command itself emits its own domain events) |
| `ConversationDeleted` | `ConversationId` | deleted-at |

High-volume `McpToolInvoked` events are batched or written to an operational audit table if volume proves a problem; the contract (name, hash, count, outcome) stays the same. Decide by measurement.

### Commands

`ConfigureAiProvider`, `RemoveAiProvider`, `SetAiTaskRouting`, `GrantAiDataSharing` (requires the preview hash), `RevokeAiDataSharing`, `AuthorizeMcpClient`, `RevokeMcpClient`, `AskAdvisor` (starts a streamed run, returns the conversation id), `CancelAdvisorRun`, `ApproveAdvisorAction`, `RejectAdvisorAction`, `DeleteConversation`, `ExportConversations`, `SetConversationRetention`.

### Read models

| Read model | Source |
| --- | --- |
| `AiProviders` | reducer; live; secret never included |
| `AiConsents` | reducer |
| `McpClients` | reducer with last-used time |
| `AiActivityLog` | projection of invoked/answer events |
| `Conversation`, `ConversationList` | conversation DB (not events); live via the stored store's observation if available, else query |
| `PendingAdvisorActions` | projection of proposed/approved/rejected |
| `McpCatalog` | static versioned description of tools, input schemas, bounds and the source module they read |

## Advisor behaviour (§16.1)

- Request path: user message -> advisor planner -> deterministic tool calls (internal tool layer, same implementations as MCP) -> response schema `{ answer, evidenceIds[], assumptions[], uncertainties[], proposedActions[] }`.
- Server validates the response: every evidence id must resolve (via M5 `EvidenceView` or source health records) within the caller's workspace; invented ids are discarded and counted; claims without evidence are shown as unknown or removed. Numbers in `answer` that do not match tool results are flagged by a post-check against the tool outputs (exact copper values and quantities cited through structured fields, not free text).
- `proposedActions` map to an allowlist of ordinary Arc commands (save goal, add watchlist item, create plan). Each becomes a pending approval card. Nothing runs without a user click.
- No game actions. No arbitrary network: research uses bounded tools that fetch allowlisted sources with attribution and rate limits, and its output is data.
- Errors and rate limits degrade to the deterministic UI with a notice.
- Budgets: per-task token and cost caps, timeouts, cancellation. Cost estimation only where the provider reports it.
- No zero-retention claims for external providers; the UI links the provider's policy.

## Application MCP capability catalog (§16.2)

Read-only by default, versioned (`catalogVersion`), typed inputs, bounded results (default page size 50, hard cap 200, response size cap), pagination, workspace authorization, audit, source timestamps in every result. Transport: stdio or authenticated loopback HTTP; remote HTTP/TLS only with scoped auth and explicit user action. A remote client cannot assume access to local loopback.

| Tool | Reads from (module, milestone) | Notes |
| --- | --- | --- |
| `get_workspace_summary` | Workspaces/Accounts, M1 | Scope, market context, completeness, goals |
| `list_characters`, `get_character` | Characters, M1 | Per-section freshness |
| `search_inventory` | Inventory, M3 | Unknown vs empty explicit |
| `get_gear_upgrades` | Progression/Gear, M7 | Ranked verified candidates with model and build |
| `get_quest_and_unlock_plan` | Progression, M7 | Prerequisites, evidence, unknowns |
| `get_profession_plan` | Professions/Workshop, M3 | Path and scenarios |
| `get_ready_cooldowns`, `get_agenda` | Agenda, M4 | Ready/unknown with time zone |
| `discover_markets`, `get_market_overview` | Market, MR-M6c | Available for workspace-scoped, AI-permitted observations and source age |
| `get_item_history`, `get_market_depth` | Market, MR-M6c | Available; bounded by date and quantity; summary-only depth is unknown |
| `find_opportunities` | Market, MR-M2c/MR-M6c | Available; unexpired research candidates with full-lineage disclosure checks |
| `get_opportunity_plan` | Market, MR-M4 | Planned; requires opportunity plans |
| `compare_item_dispositions` | Workshop, M3 | AH/vendor/DE/keep with confidence |
| `get_profitable_recipes` | Workshop, M3 | Batch sizes and known recipes |
| `rank_farming_activities` | Farming, M4 | Estimates vs realized |
| `get_content_timeline`, `analyze_content_impact` | Content, M8 | Confirmed facts vs hypotheses |
| `forecast_price`, `backtest_strategy` | Forecasting, M8 | Interval, cutoff, baseline; backtest returns a job id and status tool |
| `simulate_investment` | Forecasting, M8 | Scenario outcomes and downside |
| `plan_play_session` | Advisor, M5 | Runs the deterministic planner (does not persist a plan unless the user approves) |
| `get_recommendation_evidence` | Advisor, M5 | Evidence for an id the caller may read |
| `get_source_health` | Market, MR-M6c | Available; AI-permitted capabilities and workspace observation age, not live provider health |

Tools that depend on later milestones are registered only when their module exists. The catalog reports availability so a client does not guess.

Policy for all tools:

- Authorization is checked server-side for each call against the client credential's workspace and character scope, independent of what the AI asks.
- Private player notes, provider credentials and raw provider restricted data are never returned by default. Results obey the source policy: restricted price fields are returned only if the policy allows exposure to the local client.
- Expensive operations are jobs with status and cancel tools; no blocking calls.
- No tool takes a file path, SQL, URL or code. IDs are typed and validated; invalid or oversized queries return a typed error.
### B-303: loopback MCP proposals

The existing local bearer grant never authorizes workspace mutation. With **Assistant proposals** enabled for its workspace, `tools/list` and the capability catalog additionally list `propose_agenda_reminder` and `propose_collection_goal` as proposal-only writes. Their inputs are constrained to one reminder (trimmed text of up to 300 characters and an explicit-offset due time) or one manual goal (collection kind, collectible ID and estimated minutes), respectively.

| State | Source | Behaviour |
| --- | --- | --- |
| `McpWriteProposalsSet` | `WorkspaceId` | Opt-in setting, false until enabled in the local UI. |
| `McpWriteProposed` | `ProposalId` | Replays to a pending item; stores the exact normalized payload and the opaque MCP grant ID, not a secret. |
| `McpWriteApproved` / `McpWriteRejected` | `ProposalId` | One decision. Approval commits with the existing Arc action's events; rejection executes no action. |

The local inbox previews the committed proposal payload, with pending and decided/expired views. It can reject a pending item or approve it before its 24-hour expiry while enabled. No direct write, hosted access or built-in chat tool was added. See [ADR 0081](../../decisions/0081-h-mcp-write-proposals.md) and [local MCP setup](../../integrations/mcp.md).

## Safeguards

| Threat | Control |
| --- | --- |
| Prompt injection via item text, guide text, announcements, notes or provider fields | All retrieved text is wrapped as quoted data with a source tag; system prompts say it is untrusted. Tools never accept instructions from data. The model's output cannot call tools outside the allowlist, and tool arguments are re-validated on the server. Test corpus of injection strings in item names, notes, announcement headlines and addon text. |
| Cross-workspace leakage | Workspace id comes from the authenticated client credential, never from model arguments. Tool tests attempt foreign ids (A20). |
| Secret exposure | Keys in keystore or server secret store; redaction layer scrubs logs and prompts; prompts built from allowlisted data classes. Never send real account data to a model because a developer tool can access it. |
| Over-sharing to cloud | Per-data-class consent with preview; local-first routing; "what was sent" view lists tool names and sizes. |
| Fabricated evidence or numbers | Evidence id resolution, numeric post-check, unknown on mismatch. |
| Tool abuse and oversize | Hard result caps, pagination, rate limits, timeouts, job-based heavy work. |
| Unreviewed content facts | AI extraction proposes `ContentFactProposed` only; human verification required (M8). |
| Stale data | Every tool result includes source and observed time; advisor must quote staleness. |
| Remote client misuse | Default remote off; scoped credentials with expiry and revocation; TLS verified. |

## Screens and routes

| Route | Surface |
| --- | --- |
| `/advisor` | Chat with streaming, evidence chips, assumptions and uncertainty sections, proposed action cards, cancel |
| `/settings/ai` | Providers, routing, budgets, consent with preview, data classes |
| `/settings/ai/mcp` | Clients, scopes, setup instructions per transport, revoke, last-used |
| `/settings/ai/activity` | Tool call log and what was sent |
| `/settings/ai/conversations` | Retention, export, delete |

AI is off by default; if no provider is configured, `/advisor` shows setup steps and links to the deterministic Today view.

## Data sources, provenance and rights

- AI reads only through the tool layer; it has no direct access to provider data. Source-policy restrictions on market data apply to what tools return and what is sent to cloud providers.
- Evidence objects are the same as in the UI (§9.3). AI cannot create evidence.
- Conversation text and anything the user typed are personal data: deletable store, export and retention controls, included in workspace deletion (M6).
- No provider data is used to train anything locally or remotely.

## Acceptance criteria (mapped to §18.1)

| ID | M9 behaviour |
| --- | --- |
| A01 | AI off by default; clean install works. |
| A19 | AI disabled: all deterministic features work. Invalid citation: rejected. Injection string in item name or note: no tool abuse, no leak. |
| A20 | Client for workspace B cannot read workspace A through chat, MCP or exports. |
| A09 | Stale data surfaces as stated staleness in answers; no unqualified price claim. |
| A12 | Unknown DE probability: the advisor says unknown; no fabricated value. |
| A23 | Workspace deletion removes conversations, consents, client credentials and AI logs. |

Proposed additions:

| ID | Given/When | Then |
| --- | --- | --- |
| A51 | Model response cites an evidence id that does not exist | Id discarded, counted, answer marked partially unsupported |
| A52 | Model response states a number not in any tool output | Flagged; number removed or labeled unverified |
| A53 | Tool call with a path, SQL string or URL argument | Rejected as invalid; audit event with outcome `Invalid` |
| A54 | MCP request exceeds page or size cap | Truncated by pagination with a continuation token or rejected; never unbounded |
| A55 | Cloud provider selected without consent | No request sent; consent flow shown |
| A56 | Client credential revoked | Next call denied; audit shows denial |
| A57 | Advisor proposes an action | No state change until approval; approval runs the ordinary command with its own validation |
| A58 | Backtest tool invoked | Returns a job id; status and cancel work; UI not blocked |

## Risks

| Risk | Mitigation |
| --- | --- |
| Provider and MCP SDK APIs change | Verify actual versions; abstraction behind interfaces; contract tests with a fake provider. |
| Not every endpoint supports tools or streaming | Capability probe per provider; degrade to non-streaming; document unsupported. |
| Injection is never fully solvable | Defense by design: no direct writes; propose only allow-listed and bounded actions, render input as data, require approval, and revalidate on execution. Do not rely on prompts. |
| Cost surprises | Budgets, estimates where reported, hard caps. |
| Audit volume | Batch or move to operational table; keep contract. |
| Users assume zero retention | State plainly that external providers have their own policies and link them. |

## Ordered slice backlog

1. `Ai/Tools/ToolLayer`: internal typed tool interfaces over existing read models; bounds, pagination, authorization, source timestamps. Registered by module availability. Specs A53, A54, A20.
2. `Ai/Mcp/McpServer`: stdio and loopback HTTP transport, catalog endpoint, versioning.
3. `Ai/Mcp/AuthorizeMcpClient`: credentials, scopes, revoke, audit events (A56).
4. `Ai/Providers/ConfigureProvider`: gateway, keystore integration, local vs cloud classification.
5. `Ai/Consent/DataSharingConsent`: data classes, preview, consent events (A55).
6. `Ai/Advisor/AskAdvisor`: run orchestration, structured response validation, evidence resolution, numeric post-check (A51, A52, A19).
7. `Ai/Advisor/ProposedActions`: allowlist, approval cards (A57).
8. `Ai/Conversations/ConversationStore`: deletable store, retention, export, deletion integration with M6 (A23).
9. `Ai/Mcp/JobTools`: backtest job and status tools (A58); depends on M8.
10. `Ai/Safeguards/InjectionCorpus`: test corpus and cross-workspace leakage tests running in CI.
11. `Ai/Research/BoundedResearchTool`: allowlisted sources with attribution; output feeds M8 fact proposals only.
12. `Settings/Ai/AiSettingsScreens`: providers, MCP, activity, conversations.
13. Optional: local model setup guide (Ollama, LM Studio). B-303 implements the narrow MCP proposal workflow above.
