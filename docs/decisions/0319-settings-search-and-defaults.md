# ADR 0319: Search Settings and review overrides in place

- Status: Accepted, implemented and unverified
- Backlog: B-518 (builds on B-005 and B-414)

## Context

Settings spans many panels and pages. Users need to find a preference without browsing every panel and to get back to defaults without re-entering values. Some defaults depend on the operating system or are inherited from a broader scope. Some Settings actions, such as importing a file, have no default.

## Decision

- Maintain an English and Norwegian Bokmål index in the Settings frontend. Match case-insensitive terms against the localized name and description, then link to the existing Settings section or page. Keep entries tied to the section's visibility; do not index user data, current values or secrets.
- Build the change list from existing live read models and browser preference providers. Show whether each row affects this browser, the active workspace, this browser for the active workspace, or the installation. Never treat an unavailable read as proof that settings are at their defaults. Non-demo notification settings are not compared in demo mode.
- Include language, theme, character shortcuts, workspace and device display preferences, evidence age limits, equipment warnings, browser notification opt-in and categories, notification delivery policy, goal deadline lead time, and market retention policy. A saved display or retention override counts as custom because it replaces an inherited policy, even if some explicit values match the default.
- Reset a row via the same command or browser setter as its Settings form. For evidence and equipment rows, submit the default for that field and retain the other fields from the current workspace read model. For whole-policy resets, name and reset the policy as a unit. Keep resets disabled until the write and its observed result are known, or report that the reset could not be confirmed.
- Do not add a global reset or infer defaults for actions, integration credentials, provider setup or workspace data. Do not add events, projections, journal kinds, routes or addon behavior.

## Consequences

New settings are not discovered automatically: add their name, description and target to the index, and only add a change-list row if an existing default and safe reset are defined. The list shows current overrides, not a change history. Existing whole-policy commands retain their current concurrency and validation behavior.
