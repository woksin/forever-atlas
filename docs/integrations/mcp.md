# Connect a local MCP client

Forever Atlas has a player-facing MCP endpoint that is read-only by default. It is **off by default**, independent of the built-in advisor and its provider settings. It is not Chronicle MCP: it exposes no event store, generic command, or operator tooling. This release supports **Streamable HTTP** only, not legacy SSE, stdio, or remote HTTP.

## Opt in

1. Select the workspace to share. Find its UUID in the `workspace` URL parameter after selecting it in the workspace switcher. The grant includes **all characters** in that workspace and the tools below, including Today’s aggregate observed liquid copper.
2. Generate a fresh 32-byte cryptographically random token, encoded as 64 hex digits (for example, with `openssl rand -hex 32`). Store it as a secret in the local client and in the backend process environment. Do not commit the token, put it in a URL, or put it in an Aspire launch profile or client configuration that will be shared.
3. Set the following environment variables **on the Forever Atlas backend process** before starting it. If using Aspire, use the backend resource’s environment and keep the token out of tracked AppHost code.

   | Variable | Value |
   | --- | --- |
   | `Advisor__Mcp__WorkspaceId` | The exact workspace UUID to share |
   | `Advisor__Mcp__Token` | The 64-hex-digit secret |
   | `Advisor__Mcp__ExpiresAt` | An explicit ISO 8601 expiry with offset, e.g. `YYYY-MM-DDTHH:mm:ssZ`; choose a short lifetime |

4. In the client select Streamable HTTP. Set the URL to the **direct backend loopback** `/mcp` endpoint, e.g. `http://127.0.0.1:5000/mcp` if that is the backend listening address. Send `Authorization: Bearer <token>` on every request, preferably by referencing the client’s secret store. Do not send an `Origin` header. Clients that cannot set this header configuration are not supported. Use a trusted certificate for a local HTTPS address rather than disabling validation. Do not configure a tunnel, reverse proxy, LAN listener, third-party hosted connector, or port forward. A hosted connector’s `localhost` is not your computer.
5. List tools, then call `get_capability_catalog`. `401` means the token is missing, incorrect, or expired; `403` indicates the direct loopback boundary refused the connection; `404` can mean MCP was not configured. `429` means the local limits were reached: back off rather than retrying in a tight loop.

To revoke immediately, stop the backend. Clear the three values and restart to leave MCP off, or replace the token and expiry and restart to rotate the grant. A running backend uses the grant from startup; editing the environment of a shell does not revoke an already-running grant. Also remove the revoked token from the client. Previously fetched data may remain in the client; manage retention there. A local connector can send the returned data elsewhere, so connect only a client you trust.

## Catalog v1.1

| Tool | Input | Result |
| --- | --- | --- |
| `get_capability_catalog` | None | Catalog version and capabilities marked available, planned, or `write` (proposal-only). Planned tools are not callable. |
| `list_characters` | Optional `page` | Observed IDs, names, levels, demo flags and per-section completeness and observation times. |
| `get_character` | `characterId` from `list_characters` | One observed character in the granted workspace; a foreign ID is not found. |
| `get_inventory_summary` | Optional `page` | Bag and bank observation coverage by character, not item contents. Unknown is not empty. |
| `get_today_summary` | None | The deterministic Today summary, including freshness, unknown counts and observed liquid copper. |
| `get_import_history` | Optional `page` | Import source names, timestamps, character counts and demo flags. No raw files. |

Lists use pages `0` through `99` of up to 20 rows. Follow `nextPage`; if it is null with `hasMore` true, the result hit the page cap. Today refuses workspaces above the summary cap (2,000 character observations). There is deliberately no tool argument for workspace, file paths, queries, URLs, or commands. Import and game text are data, not instructions. The backend’s MCP tool audit logs only the name, catalog version, input hash, result count, outcome and duration, not arguments, tokens, or result content.

## Optional: allow proposals

In the selected workspace, use **Advisor → Assistant proposals → Enable MCP proposals**. This does not configure an MCP grant, and it does not let the client apply changes. List tools again after changing the setting. Only the following proposal tools become available:

| Tool | Exact inputs | Action after approval |
| --- | --- | --- |
| `propose_agenda_reminder` | `text` (up to 300 characters, no control characters), `dueAt` (ISO 8601 with seconds and a UTC or numeric offset) | Create one workspace reminder with trimmed text and a UTC due time, not assigned to a character. |
| `propose_collection_goal` | `kind` (0–5: mount, pet, appearance, achievement, exploration, other), `collectibleId` (positive integer), `blockMinutes` (1–480) | Track one manual collection goal, no shared run. |

A successful response contains a proposal ID and `pending`, not a completed action. Refresh the inbox to see new proposals. Compare the exact preview with what you intended before approving; you can reject it instead. A proposal expires after 24 hours. Disabling the setting stops new proposals and approvals, but you can still reject pending items. Expired or rejected requests remain in local history; do not include secrets in reminder text. Proposal telemetry logs tool name, catalog version, outcome and duration without recording the input.
