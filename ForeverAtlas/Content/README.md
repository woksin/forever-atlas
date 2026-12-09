# Content page

`ContentPage` composes the timeline, review, forecasts and backtests. Routing stays in the outer React component: the pathname chooses the initial tab only, and activating Review pushes `/content/review` while the other tabs push `/content`. The correction shortcut uses the same transition. A location change does not reset the tab on an already mounted page; do not key the page by location or derive its selected tab from the URL on every render without a history behavior change.

The Arc view model owns the opened fact ID, resolves the inline panel against the latest timeline rows, and maps announcements to the proposal form's options. Both generated live query hooks stay in the bound view, mounted across tabs; the view model does not copy or subscribe to their results.

## Tab compatibility exception

Keep MUI `Tabs` and `Tab` here until Components exposes manual keyboard activation. Components 4.82.0 neither exposes `keyboardActivation` nor forwards it through the typed tab parts; it uses React Aria's automatic selection. The Content tabs must move focus with arrows and Home/End without changing panels or pushing history until Enter or Space activates the focused tab. `selectionFollowsFocus={false}` preserves this with MUI. The correction action uses the Cratis Components button; page layout and typography use native elements and colocated CSS.

At the browser gate, check direct entry at both paths, keyboard focus versus selection and URL changes, Back/Forward, and inline fact selection across tab changes. Also check the localized labels, announcement options, and text scaling in the existing Atlas shell.
