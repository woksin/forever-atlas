# ADR 0311: Opt-in Connector background watch

Status: Accepted, unverified (B-514).

## Decision

Run the existing Connector watcher in an opt-in `watch` mode. Use per-user login files rather than a service, registry entry or native tray UI: a macOS LaunchAgent, a Windows Startup script or a Linux XDG Autostart entry. Register and remove them only via explicit CLI commands. Registration is for the published executable and default local configuration, applies at the next login and passes only `watch`. Refuse links, unsafe ownership or permissions, and paths the Connector cannot verify. Never put the configuration path, pairing keys or workspace details into the generated files.

`pause` and `resume` create and remove an empty, config-adjacent marker. Pause suppresses automatic imports and generated-cache refreshes without clearing cursors or blocking workspace erasure. An in-flight operation can finish, and repeated file writes can coalesce while paused. Resume reconciles the current files; it does not start a stopped process. Existing foreground `sync` remains explicit and independent of Pause. The watcher waits out transient app unavailability without bypassing the workspace-erasure check or retrying rejected authorization indefinitely.

Use the existing local `doctor` and `status` as the tray alternative. They show whether automatic work is allowed and whether login startup is registered, not whether a process is alive. Doctor reports the result of its local checks, observed per-file activity and existing logout/reload hints. Settings → Sources displays a passive notice derived from the latest recorded non-demo Connector import. No push, toast or sound is delivered, including during quiet hours. There are no new endpoints, workspace preferences, events or addon changes. No game process is controlled.

## Verification

Builds and runtime behavior are unverified. Check sign-out/sign-in, removal, unsafe-path rejection, app startup after login, pause through a SavedVariables write, resume, erasure while paused, and the existing status surfaces on supported platforms. Windows Script Host and a Linux desktop with XDG Autostart support are prerequisites for their respective login items.
