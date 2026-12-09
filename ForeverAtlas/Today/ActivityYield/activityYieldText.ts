// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const activityYieldText = defineTranslations('en', {
    title: 'Realized gold per hour',
    period: 'History period',
    lastDays: 'Last {days} days',
    basis: 'Past results, not Today estimates. Ranges show observed lows and highs from at least {minimum} rated sessions; they are not forecasts. As of {when}.',
    demo: 'Demo results are not used. Select a real workspace to compare recorded sessions.',
    activity: 'Activity',
    finished: 'Finished sessions',
    rated: 'Rated sessions',
    rate: 'Observed low–high',
    range: '{range} gold/h',
    insufficient: 'Insufficient evidence',
    notRecorded: 'Not recorded',
    purse: 'Farming purse movement (unverified; may include transfers, not counted as realized yield): {range} · {count} rated sessions',
    farming: { label: 'Farming', detail: 'Requires at least one active minute and recorded net cash. Unsold loot is not cash.' },
    cooldownCrafts: { label: 'Cooldown crafts', detail: 'Cooldown timers and estimated output values do not record active crafting time matched to realized cash.' },
    auctionTrading: { label: 'Auction trading', detail: 'Trade and sale records do not track time spent trading.' },
    raidCash: { label: 'Raid cash', detail: 'Raid plans and lockouts do not record active raid time matched to realized cash.' },
}, {
    nb: {
        title: 'Realisert gull per time',
        period: 'Historikkperiode',
        lastDays: 'Siste {days} dager',
        basis: 'Tidligere resultater, ikke Today-estimater. Intervallene viser observerte minimums- og maksimumsverdier fra minst {minimum} målte økter, ikke prognoser. Per {when}.',
        demo: 'Demodata brukes ikke. Velg et ekte arbeidsområde for å sammenligne registrerte økter.',
        activity: 'Aktivitet',
        finished: 'Fullførte økter',
        rated: 'Målte økter',
        rate: 'Observert min–maks',
        range: '{range} gull/t',
        insufficient: 'Ikke nok grunnlag',
        notRecorded: 'Ikke registrert',
        purse: 'Gullbevegelser i farmøkter (ikke verifisert; kan omfatte overføringer og regnes ikke som realisert avkastning): {range} · {count} målte økter',
        farming: { label: 'Farming', detail: 'Krever minst ett aktivt minutt og registrerte nettopenger. Usolgt bytte regnes ikke som penger.' },
        cooldownCrafts: { label: 'Produksjon med nedkjølingstid', detail: 'Nedkjølingstimere og estimerte produktverdier viser ikke aktiv produksjonstid knyttet til realiserte inntekter.' },
        auctionTrading: { label: 'Auksjonshandel', detail: 'Handels- og salgsposter viser ikke hvor mye tid som ble brukt på handel.' },
        raidCash: { label: 'Raidinntekter', detail: 'Raidplaner og lagringer viser ikke aktiv raidtid knyttet til realiserte inntekter.' },
    },
});
