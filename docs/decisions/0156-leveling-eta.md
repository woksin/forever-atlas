# ADR 0156: Per-character leveling ETA

## Status

Accepted. Not built, tested or run; generated proxies and runtime behavior are unverified.

## Decision

Use level 60 for the supported WoW Forever game, the cap documented as verified from a secondary source in [Addon landscape, §2](../product/ADDON_LANDSCAPE.md#2-what-wow-forever-is-and-what-curseforge-lists). If the character's observed level exceeds that cap, do not apply it: show the next level by default and accept a higher whole-number target for the current view. Without an observed current level, show no ETA. At a known cap, show that the character has reached it. The current level is the highest positive level in the directory, retained progression snapshots or dated level-up moments for that character.

Derive two independent sets of completed-level durations from retained data:

- **Played time:** subtract time on the level from the `/played` total to get the played total at that level's start, as in the Played Time panel. Subtract start totals from consecutive levels. Do not use estimated session time.
- **Calendar time:** subtract dates of consecutive level-ups, including time away from the game. Prefer the Forever Atlas level-up snapshot when both it and an AutoBiographer journey moment report the same level.

Never interpolate across missing levels or use non-positive intervals. On each clock independently, use up to the five highest completed levels with a usable interval and show the sample size. Fewer than two measured completions on that clock means no range. Multiply the observed min, median and max durations by the number of levels to the target. This treats the current level as a full level even if it is already in progress; it neither predicts a specific completion date nor assumes an XP table or that the future pace is identical. It is a scenario range, not a confidence interval.

The character hub and Progression → Leveling use the same live query, scoped to the selected workspace and character. No change to event schemas or retention. Newly seeded demos use labeled synthetic `/played` and level-up observations; existing demo workspaces are not backfilled.
