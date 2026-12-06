# ADR 0301: Weekly review in Recap

Status: Implemented, unverified (B-504).

## Context

B-342 Recap already selects an ISO week and summarizes dated records. Its advice scorecard compares linked farm estimates and outcomes, not Week plan blocks. B-349 Week plan records player intentions, not outcomes. Extend Recap rather than add another retrospective route or change the meaning of a block.

## Decision

- Compare the current plan for the selected Monday–Sunday dates with available observations and player marks, using the selected time zone for instants and the plan's original calendar dates for blocks. The review is not a frozen snapshot; editing the plan or undoing a completion can change it.
- Match a saved Today recommendation to its linked finished farm session or its exact completed action occurrence. Match a linked account goal to its recorded milestone. One record does not satisfy multiple blocks. A closed week's matchable block with no match is a recorded miss, not proof the activity did not occur. Blocks without reliable dated linkage (including manual and Workshop blocks, and Agenda items without a persisted evidence link) stay unknown. A lockout sighting is distinct from a raid entry; neither means a clear.
- Use counted realized ledger lines for the weekly net and up to five positive character nets. No counted data is not zero; no pending sale or provisional loot value is added.
- Copy eligible unmatched Today/goal blocks from the most recently closed week to the same day and time of the current week using the existing placement command. The original stays put. The screen checks for an identical copy; that check is not an atomic cross-client guarantee.
- Save three 300-character fields in `weekly-reflection-saved`, on the workspace stream keyed by the Monday date (one current record per week, up to 520 saved weeks). A blank save clears that week's current value. Recent changes records the week but does not show the answers; its compensation uses the same event. Erasure covers the event stream and both read models.
- The current answers are optional private backup data. Restore replays them; merge adds missing weeks and leaves conflicting weeks alone. The fields are not audited and the reflection query is not used by the advisor, support bundle or recap copy. Clearing does not redact event history; workspace erasure does.

## Verification still due

Regenerate Arc proxies and verify build and browser behavior. Verify timezone boundaries, exact evidence matches and no false matches, ledger exclusions, save/clear and undo, restore/merge, workspace erasure, and absence of reflection text in shareable surfaces. Demo workspaces do not save reflections or copy blocks; none of the screen's empty states generates fixture evidence.
