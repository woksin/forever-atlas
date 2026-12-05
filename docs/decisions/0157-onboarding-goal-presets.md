# ADR 0157: Goal presets reuse Today preferences

**Status:** Accepted (B-335)

## Context

A player should be able to choose a useful first session in `/welcome` without having to configure Today or read the setup docs first. A preset is a starting point, not a separate planning mode or a saved goal-tree node.

## Decision

Offer five optional presets before the setup checklist in `/welcome` and expose the same picker in Settings → Setup. Show the current and proposed objective and preferred activities, and preview the first checklist steps. Apply via the existing `SetPlanningPreferences` command for the selected workspace. Change only the objective and preferred kinds; preserve the time budget, reserve, risk and content preferences, custom weights and avoided kinds. Avoided kinds take precedence over preset suggestions. If current preferences cannot be read, do not apply.

After a successful command, remember the selected checklist in this browser per workspace, alongside the existing local checklist dismissal. Show the ordered guidance above the regular, observation-driven checklist; recommendations do not count as completed checks. Use existing import and feature links, including Settings → Data-quality inbox. The goal does not perform imports. Navigation has no goal-based preference, so leave it unchanged.

## Consequences

Today’s preferences remain editable and shared by the workspace; its checklist focus is local to the browser and can be chosen again without silently changing preferences. The picker requires a workspace and is optional even there. No commands, events, schema or generated proxies are added.
