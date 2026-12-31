// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const guildBankChangesText = defineTranslations('en', {
    title: 'Guild bank changes',
    notice: 'Net item changes between the last 20 readings per tab for each observing character. Readings do not show who made a change or what happened between them.',
    nextReading: 'Changes appear when the same character reads the same tab again.',
    filter: 'Filter by item name or ID',
    noMatch: 'No recorded changes match this item filter.',
    tab: '{guild} · Tab {index}: {tab} · Observed by {viewer}',
    interval: '{from} → {at}',
    firstReading: 'First available reading: {at}. Earlier changes are unknown.',
    unknownBetween: 'What happened between readings is unknown.',
    noNetChange: 'No net change in item counts.',
    itemId: 'Item #{id}',
}, {
    nb: {
        title: 'Endringer i laugslageret',
        notice: 'Netto endringer i antall gjenstander mellom de siste 20 avlesningene per fane for hver karakter som observerte den. Avlesningene viser ikke hvem som gjorde en endring, eller hva som skjedde mellom dem.',
        nextReading: 'Endringer vises når samme karakter leser av samme fane igjen.',
        filter: 'Filtrer etter gjenstandsnavn eller ID',
        noMatch: 'Ingen registrerte endringer samsvarer med filteret.',
        tab: '{guild} · Fane {index}: {tab} · Observert av {viewer}',
        interval: '{from} → {at}',
        firstReading: 'Første tilgjengelige avlesning: {at}. Tidligere endringer er ukjente.',
        unknownBetween: 'Det er ukjent hva som skjedde mellom avlesningene.',
        noNetChange: 'Ingen netto endring i antall gjenstander.',
        itemId: 'Gjenstand #{id}',
    },
});
