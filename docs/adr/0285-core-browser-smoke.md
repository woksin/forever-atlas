# 0285 — Core browser smoke tests

**Status:** Implemented for [B-027](../product/BACKLOG.md); not run.

Run Chromium at 1440, 1024 and 390 px in both application themes against one Atlas instance. Create an empty real workspace and use the existing `LoadDemoWorkspace` command to populate a separate demo workspace. Check the nine core routes for browser errors, keyboard access to a primary action, axe violations and page overflow at 390 px. Use the app's provenance labels and distinctive seed values to catch demo data in the real workspace.

Keep `/market` on its default screener in both modes. The fixture market is shared and the screener can currently select it even in a real workspace; the test is expected to expose that gap, not hide it. Browser verification and any app fix are follow-ups.

Run the suite in a separate workflow on trusted branch pushes or manual dispatch and upload the HTML report. The integration build runs `yarn install` for the pinned e2e package; the initial lockfile is deferred. This supplements the [accessibility audit](../decisions/0263-accessibility-audit.md); it does not replace manual screen-reader or zoom checks.
