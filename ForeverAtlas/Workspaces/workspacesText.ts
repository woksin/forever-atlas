// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const workspacesText = defineTranslations('en', {
    context: {
        set: 'Context: {labels}',
        notSet: 'Context: not set',
        demoData: 'DEMO DATA',
    },
    selector: {
        unavailable: 'Workspaces unavailable',
        loading: 'Loading…',
        creating: 'Creating workspace…',
        ariaLabel: 'Workspace',
    },
    deletion: {
        warning: 'This removes {name} and its account projections from Forever Atlas. It does not erase historical events, backups, or connector configuration. Stop sync and remove this workspace’s pairing from the connector. Actual game files are not deleted.',
        erasure: 'For full erasure, export anything you want to keep and follow the documented offline store cleanup process.',
        confirmLabel: 'Type DELETE to confirm',
        delete: 'Delete workspace',
        failed: 'Could not delete the workspace.',
        done: 'Workspace deletion recorded.',
    },
}, {
    nb: {
        context: {
            set: 'Kontekst: {labels}',
            notSet: 'Kontekst: ikke angitt',
            demoData: 'DEMODATA',
        },
        selector: {
            unavailable: 'Arbeidsområder er utilgjengelige',
            loading: 'Laster …',
            creating: 'Oppretter arbeidsområde …',
            ariaLabel: 'Arbeidsområde',
        },
        deletion: {
            warning: 'Dette fjerner {name} og kontoprojeksjonene til arbeidsområdet fra Forever Atlas. Det sletter ikke historiske hendelser, sikkerhetskopier eller connector-konfigurasjon. Stopp synkroniseringen og fjern dette arbeidsområdets paring fra connectoren. Selve spillfilene slettes ikke.',
            erasure: 'For fullstendig sletting eksporterer du alt du vil beholde, og følger den dokumenterte prosessen for opprydding i det frakoblede lageret.',
            confirmLabel: 'Skriv DELETE for å bekrefte',
            delete: 'Slett arbeidsområde',
            failed: 'Kunne ikke slette arbeidsområdet.',
            done: 'Slettingen av arbeidsområdet er registrert.',
        },
    },
});
