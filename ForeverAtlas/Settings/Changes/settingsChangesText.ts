// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const settingsChangesText = defineTranslations('en', {
    title: 'Settings that differ from default',
    empty: 'No settings in this list differ from their defaults.',
    loading: 'Checking saved settings…',
    unavailable: 'Some settings could not be checked. This list may be incomplete.',
    reset: 'Reset',
    resetName: 'Reset {name} to default',
    resetting: 'Resetting {name}…',
    resetDone: '{name} returned to default.',
    resetFailed: 'Could not confirm the reset of {name}. Check the setting and try again.',
    workspaceDisplay: 'Workspace display preferences',
    scope: {
        browser: 'This browser',
        workspace: 'Active workspace',
        browserWorkspace: 'This browser, active workspace',
        installation: 'This installation',
    },
}, {
    nb: {
        title: 'Innstillinger som avviker fra standard',
        empty: 'Ingen innstillinger i denne listen avviker fra standardverdiene.',
        loading: 'Kontrollerer lagrede innstillinger …',
        unavailable: 'Noen innstillinger kunne ikke kontrolleres. Listen kan være ufullstendig.',
        reset: 'Tilbakestill',
        resetName: 'Tilbakestill {name} til standard',
        resetting: 'Tilbakestiller {name} …',
        resetDone: '{name} ble tilbakestilt til standard.',
        resetFailed: 'Kunne ikke bekrefte tilbakestilling av {name}. Kontroller innstillingen og prøv igjen.',
        workspaceDisplay: 'Visningsinnstillinger for arbeidsområdet',
        scope: {
            browser: 'Denne nettleseren',
            workspace: 'Aktivt arbeidsområde',
            browserWorkspace: 'Denne nettleseren, aktivt arbeidsområde',
            installation: 'Denne installasjonen',
        },
    },
});
