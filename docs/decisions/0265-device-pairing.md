# 0265: Pair devices on a separate LAN listener

**Status:** Accepted for B-028. Tier A verification pending.

## Context

Forever Atlas is single-user and loopback-only by default. ADR 0258 establishes the loopback Host/Origin/CSRF policy and does not treat a bridge or proxy as loopback. A browser on the LAN needs authenticated access to one instance, not a second account or a new data synchronization mechanism (Master Spec §6.3 and §7.2).

## Decision

- Provision a separate listener with one exact `LocalWeb:LanHost`, `LanPort` and `LanScheme` (HTTPS by default). Require that host in `AllowedHosts`; reject wildcards. Select the LAN policy by the connection's actual local port, not Host or forwarding headers. Check the configured authority and scheme on that port. Keep the admin listener bound to loopback (both peers must be loopback); reject proxy ingress. The optional LAN profile cannot be combined with the bridge `LocalWeb:PublishedPort` exception. Provisioning does not enable LAN access; the operator must enable it in Settings on direct loopback.
- Before pairing, expose only static app shell/assets and the same-origin POST exchange (custom header, bounded JSON body). The loopback operator issues an eight-digit random code, valid for five minutes and five attempts total across all clients. Keep only its SHA-256 hash in memory; compare fixed-time after checking format. One pending code per instance; another issuance replaces it. Atomically consume it on acceptance. Restart and disabling access clear the pending code. A LAN peer can exhaust attempts and force reissue.
- Issue a 256-bit random bearer credential in a host-only `HttpOnly`, `SameSite=Strict` cookie with `Secure` on HTTPS. Save only its hash, a device ID, display name and timestamps. Never pass pairing secrets through Arc causation, Chronicle, workspace exports or support bundles. Persist state atomically in a private, instance-level registry, one writer per directory. Bind the registry to the configured authority. Deliberately cap the registry at 32 devices and checkpoint last-seen at most once per minute apart from registry changes.
- Check the current registry on each LAN request; use ADR 0258's Origin and CSRF proof on authenticated writes, with a separate LAN CSRF cookie. Disabling closes LAN access but retains devices for the next enable. Revocation deletes the record and cancels active requests/connections for that device. It cannot undo a completed write or retract data already delivered to a browser. No pairing management, Advisor or MCP grants on the LAN listener, even with a valid credential.

## Consequences

Revocation and disabling restrict access in memory and cancel active connections before writing the registry. If that write fails, report the failure and attempt to discard the stale registry so restart defaults to LAN off with no trusted devices. If storage prevents both updating and discarding the registry, a restart can restore the old access. The operator must remove the stale registry or LAN configuration before restarting.

Any paired device can read and change the single user's normal app data. Use trusted HTTPS and a LAN firewall allowlist; plain HTTP is vulnerable to interception and impersonation. No public exposure, shared hostnames with other services, proxies, replicas or tenant isolation. A stolen credential remains usable until revoked. Browser cookies expire after one year; users may also clear them and re-pair. The registry is not part of workspace or default database backups. Restoring a stale registry can resurrect revoked access; discard it and re-pair instead. See the [operator setup and recovery steps](../operations/self-host.md#optional-lan-device-pairing).

## Follow-up (B-477)

This follow-up supersedes the original HTTP, cookie lifetime and last-seen checkpoint policies above.

- Require HTTPS on the LAN listener before pairing or authenticating a device. Plain HTTP requires both `LocalWeb:LanScheme=http` and the explicit, unsafe `LocalWeb:AllowInsecureLan=true` override, flagged in Settings. Device and CSRF cookies remain `Secure` on HTTPS. Direct loopback administration is unchanged.
- Store an absolute deadline on issuance (90 days by default). The server denies new requests at that deadline or after 30 days without use, whichever comes first. Both windows are configurable; changing the absolute window affects only newly issued credentials. A legacy credential's absolute deadline is 90 days from its original issuance. The device cookie expires at the absolute deadline; idle expiry is enforced by the server. Settings shows the earlier deadline. Expired entries stay listed until revoked.
- Keep only the credential hash in the private, atomic registry; there are no Chronicle events. Record last use in memory and checkpoint at most hourly apart from other registry writes. On restart, uncheckpointed activity may be lost, shortening the idle window. Expiry is checked on each request; it does not itself disconnect already-open streams or sockets. Revoke access or disable LAN to disconnect them.
- Keep the existing five-minute, five-attempt, single-use pairing code. Attempts are shared across clients; after five failures, even the correct code is refused until the owner issues a new one. Added expiry, transport and code-abuse specs; Tier A execution remains pending.
