// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const watchedQuestText = defineTranslations('en', {
    title: 'Watched quests across characters', how: 'Use /fatlas watch in game to list quest IDs or paste links with your own label and optional group, then import the addon export.',
    empty: 'No watched quests imported.', none: 'Ungrouped', group: '{group} · {count} watched',
    context: 'Partial, unverified Forever readings. Only watched quests are shown. Ready does not mean turned in.',
    synthetic: 'Synthetic demo observations', quest: '{label} (#{id})', clientName: 'Client name: {name}', character: 'Character',
    inLog: 'In log', ready: 'Ready', turnedIn: 'Turned in', read: 'Last read', noRead: 'Not read',
    yes: 'Yes', no: 'No', unknown: 'Unknown', needs: 'Still needs turn-in',
    history: 'If the client does not report a turn-in flag, completion is unknown.',
}, {
    nb: {
        title: 'Fulgte oppdrag på tvers av karakterer', how: 'Bruk /fatlas watch i spillet for å legge inn oppdrags-ID-er eller lime inn lenker med egen etikett og valgfri gruppe. Importer deretter tilleggets eksport.',
        empty: 'Ingen fulgte oppdrag er importert.', none: 'Uten gruppe', group: '{group} · {count} fulgt',
        context: 'Delvise, ubekreftede avlesninger fra Forever. Bare fulgte oppdrag vises. Klart betyr ikke levert.',
        synthetic: 'Syntetiske demoobservasjoner', quest: '{label} (#{id})', clientName: 'Klientens navn: {name}', character: 'Karakter',
        inLog: 'I loggen', ready: 'Klart', turnedIn: 'Levert', read: 'Sist lest', noRead: 'Ikke lest',
        yes: 'Ja', no: 'Nei', unknown: 'Ukjent', needs: 'Gjenstår å levere',
        history: 'Levering er ukjent når klienten ikke oppgir leveringsstatus.',
    },
});
