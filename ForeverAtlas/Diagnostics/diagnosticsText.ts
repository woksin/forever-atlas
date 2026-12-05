// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const diagnosticsText = defineTranslations('en', {
    none: 'none',
    title: 'Diagnostics',
    unavailable: 'Diagnostics are unavailable.',
    running: 'Running health checks…',
    saved: 'Saved. The server recorded only the size and ruleset version when it created the preview.',
    bundle: {
        title: 'Support bundle',
        redaction: 'Names, aliases, tokens, keys, URL query strings, user folders in paths, IDs and notes are redacted on the server. The preview below is the exact file that is saved. Nothing is uploaded. Recent errors are not included because the app has no structured error log.',
        preview: 'Preview support bundle',
        previewAria: 'Support bundle preview',
        notRecorded: 'This bundle was built but its creation could not be recorded in the event store.',
        download: 'Download support bundle',
        buildFailed: 'The support bundle could not be built (HTTP {status}).',
    },
}, {
    nb: {
        none: 'ingen',
        title: 'Diagnostikk',
        unavailable: 'Diagnostikk er utilgjengelig.',
        running: 'Kjører helsesjekker …',
        saved: 'Lagret. Serveren registrerte bare størrelsen og regelsettversjonen da den laget forhåndsvisningen.',
        bundle: {
            title: 'Støttepakke',
            redaction: 'Navn, aliaser, tokens, nøkler, spørrestrenger i URL-er, brukermapper i stier, ID-er og notater blir sladdet på serveren. Forhåndsvisningen nedenfor er nøyaktig den filen som lagres. Ingenting lastes opp. Nylige feil er ikke med, fordi appen ikke har noen strukturert feillogg.',
            preview: 'Forhåndsvis støttepakke',
            previewAria: 'Forhåndsvisning av støttepakke',
            notRecorded: 'Pakken ble laget, men opprettelsen kunne ikke registreres i hendelseslageret.',
            download: 'Last ned støttepakke',
            buildFailed: 'Støttepakken kunne ikke lages (HTTP {status}).',
        },
    },
});
