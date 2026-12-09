// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const investmentText = defineTranslations('en', {
    title: 'Leveling investments', unknown: 'Unknown', demo: 'Demo character', none: 'Available only for active characters with an observed level below the cap.',
    horizon: 'Spending horizon (calendar days)', pace: 'Observed net gold per day: {low} to {high}',
    method: 'Consider a ready purchase only if it leaves your reserve untouched and its cost can be earned back within your horizon at the lower recorded net pace. Options are compared individually, not as a basket. Days measure the cost on that pace, not future profit or time saved.',
    sources: 'Pace uses this character’s counted ledger entries over 7, 14 and 30 days, excluding transfers. Old wallet and trainer readings cannot confirm a decision. Gear and bag asks are recent minima, not guaranteed prices or equip eligibility. Gear comes from Progression recommendations; owned gear needs no purchase. No price or benefit is assumed where evidence is missing.',
    empty: 'No supported option in the retained data; other options and their value are unknown.',
    covered: 'Covered', short: 'Not covered',
    item: 'Item {id}', score: '+{amount} weighted gear score', slots: '+{amount} general bag slots', seen: 'Observed {age}',
    columns: { item: 'Option / evidence', benefit: 'Known gain', cost: 'Cost', coverage: 'Wallet coverage', days: 'Days of lower net pace', verdict: 'Assessment' },
    kinds: { training: 'Training', riding: 'Riding', gear: 'Gear', bags: 'Bags' },
    evidence: { trainer: 'Trainer listing', ownedGear: 'Already owned', gearAsk: 'Gear target auction ask', fixtureGear: 'Demo catalog', bagAsk: 'Minimum auction ask' },
    verdicts: { useOwned: 'Use what you own', notReady: 'Not ready', save: 'Save first: not covered by spendable gold', consider: 'Consider: covered and within horizon', costly: 'Defer: covered, but exceeds horizon', unknown: 'Unknown: missing price, eligibility, budget or positive pace' },
}, {
    nb: {
        title: 'Investeringer under nivåstigning', unknown: 'Ukjent', demo: 'Demokarakter', none: 'Bare tilgjengelig for aktive karakterer med et observert nivå under maksimalnivået.',
        horizon: 'Tidshorisont for kjøp (kalenderdager)', pace: 'Observert netto gull per dag: {low} til {high}',
        method: 'Vurder et tilgjengelig kjøp bare hvis det ikke rører reserven og kostnaden kan tjenes inn innen tidshorisonten ved den laveste registrerte nettoraten. Alternativene vurderes enkeltvis, ikke samlet. Antall dager viser hvor mye kostnaden tilsvarer ved denne takten, ikke fremtidig gevinst eller spart tid.',
        sources: 'Takten bygger på karakterens medregnede regnskapsposter over 7, 14 og 30 dager, uten overføringer. Gamle målinger av lommebok og trenertilbud kan ikke bekrefte en beslutning. Auksjonsprisene for utstyr og bager er nylig observerte minstepriser, ikke garanterte priser eller bevis på at gjenstanden kan brukes. Utstyret kommer fra anbefalingene under fremdrift; utstyr du eier trenger ikke kjøpes. Pris og gevinst forblir ukjent der grunnlaget mangler.',
        empty: 'Ingen alternativer med grunnlag i de lagrede dataene. Andre alternativer og verdien av dem er ukjent.',
        covered: 'Dekkes', short: 'Dekkes ikke',
        item: 'Gjenstand {id}', score: '+{amount} vektet utstyrsskår', slots: '+{amount} vanlige bagplasser', seen: 'Observert {age}',
        columns: { item: 'Alternativ / grunnlag', benefit: 'Kjent gevinst', cost: 'Pris', coverage: 'Dekning med disponibelt gull', days: 'Dager ved lavere nettotakt', verdict: 'Vurdering' },
        kinds: { training: 'Trening', riding: 'Ridning', gear: 'Utstyr', bags: 'Bager' },
        evidence: { trainer: 'Trenerliste', ownedGear: 'Eies allerede', gearAsk: 'Auksjonspris for utstyrsmål', fixtureGear: 'Demokatalog', bagAsk: 'Laveste auksjonspris' },
        verdicts: { useOwned: 'Bruk det du eier', notReady: 'Ikke klart', save: 'Spar først: disponibelt gull dekker ikke kjøpet', consider: 'Kan vurderes: dekkes og er innenfor tidshorisonten', costly: 'Utsett: dekkes, men overstiger tidshorisonten', unknown: 'Ukjent: mangler pris, tilgang, budsjett eller positiv nettotakt' },
    },
});
