# 0183 — Share the hygiene queries with local MCP

**Status:** Implemented for B-386. Build, generated proxies, UI and MCP protocol behavior are unverified.

## Context

Today's since-last-visit digest ([ADR 0155](0155-today-since-last-visit.md)) and the Settings Data-quality inbox assembled findings in the browser. Local MCP needs the same findings without scraping screens, copying rules or bypassing the workspace boundary used by `explain_figure`.

## Decision

- Compose digest and workspace-owned quality findings in shared server-side queries. The screens consume those queries and still own localization, routes, and presentation. The visit window is start-exclusive and end-inclusive; Today still supplies its browser-local visit times. MCP gets an explicit UTC start and optional end, not the browser's visit history.
- Reuse the existing import, timer, alert, goal, auction, mail, roster, identity, coverage and addon observations. Preserve the underlying active-character filtering. Keep unavailable sections distinct from empty results, and distinguish observed records from inferred timer and mail changes. No events or stored projections are added.
- Both tools use the validated loopback workspace grant, with no workspace selector, and the existing paged and clipped observation conventions. Each row includes the same `untrustedSources` label, observation-date and age shape as `explain_figure`; dates without a trustworthy source remain null.
- Market feed diagnostics have no workspace owner. The Settings inbox still shows shared skipped-row counts through a separate app query. The MCP tool does not call it and returns an explicit `unknown` for shared market skipped rows, not zero or even a cross-workspace count or source identifier.
