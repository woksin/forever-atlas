# ADR 0031: Route ranking blends a catalog prior with measured sessions

**Status:** Accepted for M4. Not yet verified by a build or a run.

## Context

Spec §12.4 asks for a prior from the route catalog, a posterior from the player's sessions, and visible confidence. There is no licensed route catalog and no measured data yet.

## Decision

- The catalog is a synthetic fixture (`FarmRouteCatalog`); every route name carries "Sample" and its benchmark is labelled "not measured".
- A measurement is an ended session on a route with at least ten active minutes. Its rate is the expected rate (realized + estimated unsold loot) or, when loot could not be valued, the realized rate, which is a lower bound.
- Estimate = (2 × prior + n × median of measured rates) / (2 + n). The prior counts as two sessions so a single lucky run cannot take first place on its own. The median limits the pull of one outlier.
- Confidence is a label derived from the sample count: none → untested benchmark, 1–2 → experimental, 3–5 → low, 6+ → moderate. There is no "high": the method has no variance model.
- The view also shows the measured median, the lower quartile and best (from three sessions), the realized-only median, and how many sessions had unpriced loot.

## Consequences

The formula is a simple shrinkage estimate, not a Bayesian posterior with a variance model, and the UI describes it in those terms. It ignores time of day, competition, character and patch; these are spec §12.4 inputs left for later. The weights are constants in `FarmRouteLearning` and have not been calibrated against real sessions.
