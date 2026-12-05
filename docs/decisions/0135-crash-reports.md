# ADR 0135: Local crash reporting with opt-in and preview

**Status:** Accepted for B-117

## Context

The Diagnostics page already previews a redacted support bundle and downloads the previewed bytes. An optional crash history should work even when Chronicle is unavailable, let users delete or share individual reports, and never send reports to a remote destination.

## Decision

- Capture is off until the user enables it in **Settings → Diagnostics**. The app records unhandled ASP.NET request exceptions and browser errors caught by the React boundary or by `error`/`unhandledrejection`. Browser capture is best-effort; bursts within one second or while another report is in flight are coalesced. The browser checks the current setting before posting a report to the same app, and storage checks consent again under the write lock.
- Reports are allowlisted before storage. They contain a schema version, capture time, a fixed source and a fixed error category. Server reports also include up to eight first-party code locations derived from assembly metadata without file or line information. The support bundle's redactor is applied to those locations as a second pass. Raw exception messages, custom browser labels or stack traces, exception data, request URLs and query strings, headers, paths, account and character/realm names, workspace IDs and credentials are not used as report fields. Omitting arbitrary text avoids having to guess which strings are sensitive, even if player projections are unavailable.
- The capture and management endpoints reuse the direct loopback, `Host` and no-forwarding check from Diagnostics. Mutations require the app's exact `Origin` and reject cross-site Fetch Metadata before reading the body. There is no uploader or OTLP integration for these reports.
- Consent and redacted reports live in `<LocalApplicationData>/ForeverAtlas/crash-reports/state.json`, one store per local OS user, intended for a single writer process. They are app-scoped, not bound to a workspace or part of Chronicle, so workspace deletion does not touch them. Writes replace the file atomically; store state is capped at 50 reports and 256 KiB, plus one bounded temporary replacement file. Reports expire after 30 days, checked on access and swept hourly while the app runs. Turning capture off leaves previously stored reports until expiry or deletion.
- The local list key is not exported. Copy and save use exactly the JSON shown for one report. Only reports explicitly selected for the next support-bundle preview are included in it. The bundle download remains the exact previewed bytes; its audit event records size and ruleset version only.

## Consequences

Reports are less detailed than logs or stack dumps, especially in the browser. This does not capture startup failures before middleware or the React app initializes, non-request background failures, or process termination. The existing logging and OpenTelemetry pipeline is unchanged. Files copied or saved by the user are outside the store's retention and deletion controls. Access through container bridge ingress remains unverified; the loopback checks are not relaxed for it.
