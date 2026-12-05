# ADR 0025: Skill path optimizer, first version

**Status:** Accepted for M3. The chance model is an unverified assumption.

## Context

Spec §12.2 describes a staged expected-cost optimizer and lists the minimum for a first version.

## Decision

Each skill point is a stage. The expected crafts for one point are 1/p at that skill, so the expected cost of the point is the cost per craft divided by p; the cheapest recipe is chosen again at every skill level. The chance is 100% while orange, 0% when grey and assumed linear between the yellow and grey thresholds. Recipes that must be learned are searched as subsets (at most ten, cut by required skill) so a training cost is paid only when the route earns it back. The objective is net cost (reagents minus vendor recovery, plus training) or gross spend. The result shows segments, expected and buffered crafts, the materials with what is owned, every candidate at the current skill as evidence, the assumptions and the gaps. A route that cannot continue stops and says where; it does not guess.

## Consequences

The linear chance must be checked against the game before the numbers are trusted. Owned stock, market depth, reserves and trainer access do not constrain the route; recovery assumes vendor sale only. Fastest and balanced objectives, risk bounds and rare recipe sources are left for a later version.
