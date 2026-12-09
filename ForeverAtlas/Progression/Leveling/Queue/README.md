# Leveling queue

`LevelingQueuePanel` renders the saved workspace order and leveling evidence from `LevelingQueueInWorkspace`. The editor keeps one local draft for add, move and remove; Save sends that order via `SetLevelingQueueOrder`, and Discard returns to the saved order. The add picker is an action, not a saved selection.

The parent supplies `renderTargetEditor` for saved rows when target outlooks are available. Target edits are separate from ordering the queue.
