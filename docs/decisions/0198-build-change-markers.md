# 0198. Use addon probe observations as build change markers

Status: accepted (B-396). Not built or run.

## Context

A price or yield comparison can cross a change to the game client. The addon reports build, Interface and season, but does not tell us when a patch went live, which realms received it, or how it affected prices, drops or reputation. Coverage shows only the latest probe for each character.

## Decision

- Derive the workspace timeline from existing `CharacterObserved` and `ClientBuildObserved` events. Read only active, non-demo character streams. Ignore a linked-away identity's observations even if a later import routed them to the kept stream. Refresh on workspace import and active roster changes. Store no timeline and add no events.
- Compare reports in observation-time order within region, ruleset and reported project ID. The first known value of a field establishes a baseline, not a change. Repeats, missing values and conflicting known values at the same instant do not establish changes. Compare the next known value against the last unambiguous one. A marker shows values reported at that instant only: a missing build stays unknown, even when Interface or season changed. Date and age come from the probe's observation, not the import time or the client's build-date string.
- Draw dated ticks on Market item price history and the historical part of the forecast chart. Describe in-window values and ages in text, including on Activity Yield, the farm journal and route rate estimates, and reputation goal session rates. The cross-change note uses the selected history or yield interval, the rated farm interval, or the observations bracketing counted reputation sessions. A marker exactly at the interval start is shown but does not mean the interval spans it. Demo and fixture series do not get real-workspace annotations.

## Consequences

Markers describe observations in the selected workspace, not an authoritative market or realm patch calendar. Coverage can be sparse or missing, and a change can predate its first observed report. Annotations do not change any rate, ranking, scorecard or forecast model. No patch notes or inferred patch effects are shipped.
