# 0285 — Core browser smoke tests

**Status:** Superseded. The browser test suite for [B-027](../product/BACKLOG.md) was removed. Browser checks are manual.

Run Chromium at 1440, 1024 and 390 px in both application themes against one Atlas instance. Create an empty real workspace and use the existing `LoadDemoWorkspace` command to populate a separate demo workspace. Check the nine core routes for browser errors, keyboard access to a primary action, axe violations and page overflow at 390 px. Use the app's provenance labels and distinctive seed values to catch demo data in the real workspace.

Keep `/market` on its default screener in both modes. The fixture market is shared and the screener can currently select it even in a real workspace; the test is expected to expose that gap, not hide it. Browser verification and any app fix are follow-ups.

The original suite supplemented the [accessibility audit](../decisions/0263-accessibility-audit.md); it did not replace manual screen-reader or zoom checks.
