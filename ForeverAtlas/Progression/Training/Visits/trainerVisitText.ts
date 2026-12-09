// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const trainerVisitText = defineTranslations('en', {
    title: 'Observed trainer visits', target: 'Bill target level', invalidTarget: 'Enter a whole level from 1 to 255.',
    bill: 'Training bill to level {level}: {low} to {high}', last: 'Last trainer visit {age}', noVisit: 'No trainer visit recorded.',
    unknown: 'unknown', retained: 'Partial, unverified Forever readings. The estimate uses retained listings only; it is not a quote.',
    method: 'Low counts priced services marked available at the most expensive single trainer. High also includes possibly needed services and may count overlapping listings. Known services are excluded.',
    expected: 'Expected trainer names, separated by semicolons', missing: 'Expected trainers without a retained visit: {count}',
    missingUnknown: 'Number of trainers missing: unknown.',
    visit: '{trainer} · {age} · {count} service rows read', synthetic: 'Synthetic demo observations',
}, {
    nb: {
        title: 'Observerte trenerbesøk', target: 'Målnivå for kostnadsanslag', invalidTarget: 'Skriv inn et helt nivå fra 1 til 255.',
        bill: 'Treningskostnad til nivå {level}: {low} til {high}', last: 'Siste trenerbesøk {age}', noVisit: 'Ingen trenerbesøk registrert.',
        unknown: 'ukjent', retained: 'Delvise, ubekreftede avlesninger fra Forever. Anslaget bygger bare på lagrede lister og er ikke et pristilbud.',
        method: 'Lavt anslag teller prisede, tilgjengelige tjenester hos enkelttreneren med høyest sum. Høyt anslag tar også med mulige behov og kan telle overlappende tilbud. Kjente tjenester er utelatt.',
        expected: 'Forventede trenernavn, skilt med semikolon', missing: 'Forventede trenere uten lagret besøk: {count}',
        missingUnknown: 'Antall manglende trenere: ukjent.',
        visit: '{trainer} · {age} · {count} avleste tjenester', synthetic: 'Syntetiske demoobservasjoner',
    },
});
