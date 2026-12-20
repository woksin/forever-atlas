// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const buyTimingText = defineTranslations('en', {
    title: 'Usually cheapest',
    note: 'Based on when scans happened. Scans follow your play times, so gaps are not evidence of high or low prices. These are asks, not sales.',
    window: 'Last 8 weeks · {zone}',
    grid: 'Minimum asks by local weekday and hour, compared with this item’s median',
    legend: '1× is the item’s median minimum ask. Smaller values are cheaper; larger values are more expensive.',
    noHistory: 'No history',
    tooFewScans: 'Too few scans',
    day: 'Weekday',
}, {
    nb: {
        title: 'Vanligvis billigst',
        note: 'Basert på tidspunktet for skanningene. Skanningene følger spilletidene dine, så tomme ruter betyr ikke at prisene var høye eller lave. Dette er prisantydninger, ikke salg.',
        window: 'Siste 8 uker · {zone}',
        grid: 'Laveste prisantydning per lokal ukedag og time, sammenlignet med varens median',
        legend: '1× er medianen av varens laveste prisantydninger. Lavere verdier er billigere, og høyere verdier er dyrere.',
        noHistory: 'Ingen historikk',
        tooFewScans: 'For få skanninger',
        day: 'Ukedag',
    },
});
