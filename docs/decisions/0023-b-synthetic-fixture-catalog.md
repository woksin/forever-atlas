# ADR 0023: Recipes, vendor prices and disenchant rates come from a labelled synthetic catalog

**Status:** Accepted for M3. To be replaced by a verified catalog source.

## Context

No verified recipe, vendor or disenchant data exists for this game build, and the product must not present invented numbers as real (spec §2.1).

## Decision

`SyntheticCatalog` is a small in-code fixture with a version string (`synthetic-fixture-v1`) and a notice. Every query result that uses it carries the version, and every screen shows the notice. Items the catalog does not know keep their item ID and are shown as not in the catalog, with name, value and recipe usage unknown. Disenchant value is only given when the catalog has an outcome table for the item; otherwise the state says why there is none.

## Consequences

The screens work end to end with demo data and are honest about its source. All costs, thresholds and cooldown lengths are fixture values until a real catalog replaces the class behind the same lookups. Specializations, trainers and recipe sources are not modelled.
