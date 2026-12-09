# Degraded mode

`DegradedModeBanner` is mounted once in the app shell. The browser connectivity hook only describes the client. The live query supplies provider availability, evidence age and retry timing from `SourceHealth`; it shares the retry policy with the background worker, not with the browser. The banner uses the same manual refresh command as the Market Sources tab.
