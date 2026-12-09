# Diagnostics

`DiagnosticsPage` owns the page-level state: the health read, the support-bundle preview, the crash-report
attachment selection and the status message. Preview and attachment changes abort the in-flight bundle request,
so a stale response never replaces newer state. `diagnosticsApi.ts` talks to the server with `fetch` (no generated
proxy yet; downloads are local blobs) and `diagnosticsText.ts` holds the localized strings. Subfolders are
backend slices or independent panels (`Crashes/Reports/CrashReportsPanel` receives the selection by props).
Styling is colocated token CSS (`DiagnosticsPage.css`); the message uses the Components `Message`.
