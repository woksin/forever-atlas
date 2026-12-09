# Onboarding

Start with [WelcomePage.tsx](./WelcomePage.tsx) for wizard composition and [welcomeWizard.ts](./welcomeWizard.ts) for navigation rules.

## State and navigation

`WelcomePage` owns the current step, consent checkbox, and source selection as transient React state. Event handlers update that state directly, without an effect or a deferred view-model update. The wizard starts at step 0 with consent unchecked. On mount, `URLSearchParams.get('source')` seeds the source to `demo` only if the first `source` value is `demo`; otherwise it starts at `atlas`. Later query changes do not reset the selection. Workspace selection comes from `useSelectedWorkspace`, not wizard state.

`getWelcomeWizardControls` is a pure function of step, consent, and source. It derives Back and Next, blocks normal progress through the consent and source steps without consent unless demo is selected, and exposes the demo and skip-import paths on the consent step. It neither mutates state nor performs imports.

## Child boundaries

- The source step composes the Atlas addon check and connector instructions. The import step delegates to `LoadDemoButton` (passing workspace selection as `onLoaded`) or to `UploadImport` and [CharacterMapping](./Setup/Mapping/CharacterMapping.tsx). Upload is keyed by workspace and source; mapping is keyed by workspace, with row drafts and saves owned by `CharacterMappingRowViewModel`.
- The final step composes [SourceHealth](./Setup/SourceHealth.tsx) for workspace import history and [GoalSetup](./Presets/GoalSetup.tsx) for optional presets. `GoalSetup` renders [SetupChecklist](./Checklist/SetupChecklist.tsx), which derives progress from existing reads and keeps dismissal in browser storage per workspace.

## Intentional holds

- Keep the MUI buttons rendered as React Router `Link` in Welcome and the setup checklist. Components 4.82.0's link variant changes appearance, not the root element, and is not a like-for-like replacement for the existing pointer and focus feedback.
- Keep `WelcomePage` outside `withViewModel`. The pinned wrapper renders nothing while creating its view model; Welcome's first render already shows step 0 and calls the workspace hook. Arc's query-parameter object also keeps the last duplicate value, not the first value used for the demo seed. This hold is page-level; character mapping still uses `withViewModel` per row.
