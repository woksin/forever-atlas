# 0284 — Synthetic performance and Windows Connector CI

**Status:** Superseded. The dedicated performance and Windows workflows were removed. Performance measurements are manual; Connector specs run in normal CI. [B-390, B-404 and B-118](../product/BACKLOG.md).

## Context

[ADR 0197](../decisions/0197-large-workspace-performance-budget.md) defines a large synthetic workspace and performance targets, but the reference timings are still unknown. The development-only stress endpoint can populate the read workload; it cannot supply an import file and deliberately refuses import into its reserved workspace. Unix CI also cannot verify the Connector's behaviour on Windows paths.

## Decision

Use two separate fixtures in one disposable Release Aspire store. Seed the query workload with the existing full stress endpoint first. Generate reproducible SavedVariables and workspace export files from one 60-character seed, then exercise the regular preview and confirmation APIs in separate synthetic destinations. The import files contain 120,000 stacks, within the literal Lua parser's entry cap; keep the 300,000-stack import targets unmeasured rather than relaxing a production boundary to fit the test.

Time the API responses in a dedicated hosted Ubuntu workflow on `main` and manual dispatch. Record machine class, commit, raw samples and nearest-rank query p95 in an artifact and show the results in the job summary. Compare API measurements with the applicable targets as described in the [budget](../architecture/performance-budget.md); warn above 120% and fail above 200%. Failed requests or incomplete results do not pass. Do not treat these as browser or replay benchmarks, or directly compare measurements across machine classes.

Use a separate `windows-latest` job on pushes to `main` and `pull_request`. Restore and build the specs project and its references, then run only the Connector namespace. Both workflows use pinned actions, read-only repository permissions and no repository secrets. They do not modify the main CI or release workflows.

## Consequences

The first complete CI run supplies measurements to record beside the targets; none are inferred from source. Inventory response size may fail until the query is paged. Full-size import, projection rebuild and browser interactions still need separate reference measurements. The Windows lane uses the existing specs and their platform skips, so it does not claim to verify privileged symlink creation on Windows.
