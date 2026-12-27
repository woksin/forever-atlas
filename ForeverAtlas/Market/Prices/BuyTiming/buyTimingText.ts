// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const buyTimingText = defineTranslations('en', {
    title: 'Usually cheapest',
    note: 'Based on when scans happened. Scans follow your play times, so gaps are not evidence of high or low prices. These are asks, not sales.',
    window: 'Last 8 weeks · {zone}',
    grid: 'Minimum asks by local weekday and hour, compared with this item’s median',
    cheapest: 'Lowest so far: {day} at {hour}, {percent} below the usual price.',
    noCheaperTime: 'No weekday or hour has been cheaper than the usual price so far.',
    legend: 'Each square is the difference from the item’s median minimum ask. Empty squares have too few scans, and hours outside the scans are left out.',
    noHistory: 'No history',
    tooFewScans: 'Too few scans',
    day: 'Weekday',
}, {
    nb: {
        title: 'Vanligvis billigst',
        note: 'Basert på tidspunktet for skanningene. Skanningene følger spilletidene dine, så tomme ruter betyr ikke at prisene var høye eller lave. Dette er prisantydninger, ikke salg.',
        window: 'Siste 8 uker · {zone}',
        grid: 'Laveste prisantydning per lokal ukedag og time, sammenlignet med varens median',
        cheapest: 'Lavest så langt: {day} kl. {hour}, {percent} under vanlig pris.',
        noCheaperTime: 'Ingen ukedag eller time har vært billigere enn vanlig pris så langt.',
        legend: 'Hver rute viser forskjellen fra medianen av varens laveste prisantydninger. Tomme ruter har for få skanninger, og timer utenfor skanningene er utelatt.',
        noHistory: 'Ingen historikk',
        tooFewScans: 'For få skanninger',
        day: 'Ukedag',
    },
});
