# 0193. Capture gap hints are derived on read

Status: accepted (B-393). Not built or run.

## Context
Data coverage and the data-quality inbox said a section was missing or stale and gave one generic action. Most gaps are a window the player never opened. The export carries per-section capture times and the root `addonVersion`, but no per-section writer version.

## Decision
- No new events or stored hints. `CaptureHints` (server) derives, per active character and section: the in-game step (`openTradeSkill`, `openBank`, `openMailbox`, `openAuctions`, `openRaidInfo`, `enableObserver`, `logOut`), and the addon version.
- The addon version of a section is that of the earliest imported export of the character that is not older than the section's capture time, and only when the batch source is the Forever Atlas addon and states a version. Otherwise it is unknown, shown as "addon version unknown (too old to say)". Sections with no capture time have no version.
- `CoverageGap` (the shared inbox query) carries `Step` and `AddonVersion`, so the inbox and MCP `list_data_gaps` get them; the age comes from the existing `ObservedAt`. Data coverage reads the same query for the version and mirrors the step table in `coverage.ts` (partial-only gaps are not inbox findings, so they show no version).
- Archived and linked-away characters are excluded from the evidence.
- `/atlas stale` adds the capture age from the local observation time. It does not show a version: the addon does not store one per section.

## Consequences
The version is an inference from import history, not a recorded fact; it is wrong if the addon was upgraded between capture and export. Recording a version per section in the export would need a schema decision.
