// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const trainingAssistantText = defineTranslations('en', {
    title: 'Training assistant', training: 'Observed training', riding: 'Observed riding', unknown: 'Unknown',
    noCharacter: 'No active character selected.', demo: 'Demo character',
    observedOnly: 'This uses retained trainer listings, not a spellbook. States are as last seen; visit the trainer again to verify availability and price. Unseen offers and localized riding names may not be identified.',
    noTraining: 'Training is unknown until trainer services are observed.',
    noRiding: 'Riding skill, requirements and cost are unknown: no recognized riding offer was observed.',
    budget: 'Wallet: {wallet} · Gold reserve: {reserve} · Spendable: {spendable}',
    noReserve: 'Not set', seen: 'Observed {age}',
    summary: 'Observed level: {level} · Total for observed training available at this level: {total} · Wallet coverage: {coverage} · Next observed training level: {next}',
    covered: 'Covered', short: 'Not covered', notApplicable: '—',
    goals: 'Open gold goals', agenda: 'Open agenda',
    columns: { service: 'Service / rank', level: 'Required level', status: 'Status', cost: 'Cost', coverage: 'Wallet coverage', seen: 'Last seen' },
    states: { known: 'Learned', available: 'Available at this level when seen', unavailable: 'Unavailable when seen', later: 'Above current level', eligibility: 'Available when seen; current eligibility unknown' },
}, {
    nb: {
        title: 'Treningsassistent', training: 'Observert trening', riding: 'Observert ridning', unknown: 'Ukjent',
        noCharacter: 'Ingen aktiv karakter valgt.', demo: 'Demokarakter',
        observedOnly: 'Oversikten bygger på lagrede trenerlister, ikke en tryllebok. Status viser siste observasjon. Besøk treneren igjen for å bekrefte tilgjengelighet og pris. Tilbud som ikke er sett, og lokaliserte navn på rideferdigheter, kan mangle.',
        noTraining: 'Treningsmulighetene er ukjente inntil trenerens tilbud er observert.',
        noRiding: 'Rideferdighet, krav og pris er ukjent: ingen gjenkjente ridetilbud er observert.',
        budget: 'Lommebok: {wallet} · Gullreserve: {reserve} · Disponibelt: {spendable}',
        noReserve: 'Ikke satt', seen: 'Observert {age}',
        summary: 'Observert nivå: {level} · Sum for observert trening tilgjengelig på dette nivået: {total} · Dekkes av disponibelt gull: {coverage} · Neste observerte treningsnivå: {next}',
        covered: 'Dekkes', short: 'Dekkes ikke', notApplicable: '—',
        goals: 'Åpne gullmål', agenda: 'Åpne agenda',
        columns: { service: 'Tilbud / rang', level: 'Nivåkrav', status: 'Status', cost: 'Pris', coverage: 'Dekning med disponibelt gull', seen: 'Sist sett' },
        states: { known: 'Lært', available: 'Tilgjengelig på dette nivået ved observasjon', unavailable: 'Utilgjengelig ved observasjon', later: 'Over nåværende nivå', eligibility: 'Tilgjengelig ved observasjon; nåværende tilgang ukjent' },
    },
});
