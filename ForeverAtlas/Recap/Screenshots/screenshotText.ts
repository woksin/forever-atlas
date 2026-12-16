// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const screenshotText = defineTranslations('en', {
    title: 'Screenshot index',
    caveat: 'Forever folder and naming unverified. The Connector reads names and modified times only.',
    notScanned: 'No screenshot listing yet. Configure the client folder as addonsInstall and run Connector screenshots --send.',
    empty: 'No supported screenshot names in the last scan.',
    skipped: 'Entries skipped: {count}',
    window: 'Match within',
    file: 'File name', modified: 'Last modified', match: 'Nearby record',
    probably: 'Probably from {record} ({gap} away)', named: '{kind}: {name}', none: 'No nearby record',
    checking: 'Checking nearby records…', incomplete: 'Some nearby records could not be checked.', unknown: 'Not enough records to check',
    sources: { session: 'play session', run: 'instance run', boss: 'boss encounter', journal: 'journal entry' },
}, {
    nb: {
        title: 'Skjermbildeoversikt',
        caveat: 'Mappen og filnavnene i Forever er ikke bekreftet. Connector leser bare navn og endringstidspunkt.',
        notScanned: 'Ingen skjermbildeoversikt ennå. Angi klientmappen som addonsInstall og kjør Connector screenshots --send.',
        empty: 'Ingen støttede skjermbildefiler i siste skanning.',
        skipped: 'Oppføringer hoppet over: {count}',
        window: 'Se etter treff innen',
        file: 'Filnavn', modified: 'Sist endret', match: 'Oppføring nær i tid',
        probably: 'Trolig fra {record} ({gap} unna i tid)', named: '{kind}: {name}', none: 'Ingen oppføring nær i tid',
        checking: 'Sjekker oppføringer nær i tid …', incomplete: 'Noen oppføringer kunne ikke sjekkes.', unknown: 'Kunne ikke sjekke alle oppføringer',
        sources: { session: 'spilløkt', run: 'instansrunde', boss: 'bosskamp', journal: 'dagboknotat' },
    },
});
