// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const overlapText = defineTranslations('en', {
    title: 'Quests your alts share',
    caution: 'A character whose quest log was not observed is shown as not observed, not as not having the quest.',
    aboutLabel: 'About this list',
    cautionDetails: 'Lists quest ids that are in the active quest log of two or more of your characters. Names are only those the client reported. Zones come from the built-in catalog where it knows the quest, otherwise they are unknown.',
    empty: 'No quest is in the observed quest logs of two or more of your characters.',
    unknownZone: 'Zone unknown',
    unknownName: 'Quest #{id} — name not reported',
    quest: 'Quest #{id}',
    character: 'Character',
    level: 'Level',
    state: 'State',
    read: 'Quest log read',
    unknown: 'Unknown',
    zoneCount: '{zone} ({count})',
    states: { inProgress: 'In progress', completedInLog: 'Completed in log', notInLog: 'Not in log', notObserved: 'Not observed' },
    characters: 'Characters carrying {name}',
}, {
    nb: {
        title: 'Oppdrag altene dine deler',
        caution: 'En karakter hvis oppdragslogg ikke er observert vises som ikke observert, ikke som at den mangler oppdraget.',
        aboutLabel: 'Om denne listen',
        cautionDetails: 'Viser oppdrags-ID-er som står i den aktive oppdragsloggen til to eller flere av karakterene dine. Navn er bare de klienten har oppgitt. Soner kommer fra den innebygde katalogen når den kjenner oppdraget, ellers er de ukjente.',
        empty: 'Ingen oppdrag står i de observerte oppdragsloggene til to eller flere av karakterene dine.',
        unknownZone: 'Ukjent sone',
        unknownName: 'Oppdrag #{id} — navn ikke oppgitt',
        quest: 'Oppdrag #{id}',
        character: 'Karakter',
        level: 'Nivå',
        state: 'Status',
        read: 'Oppdragslogg lest',
        unknown: 'Ukjent',
        zoneCount: '{zone} ({count})',
        states: { inProgress: 'Pågår', completedInLog: 'Fullført i loggen', notInLog: 'Ikke i loggen', notObserved: 'Ikke observert' },
        characters: 'Karakterer med {name}',
    },
});
