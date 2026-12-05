// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const trainingText = defineTranslations('en', {
    tab: {
        notFound: 'Character not found.',
        blocking: 'Unknown or blocking',
        title: 'Training',
        notObservedMoney: 'not observed',
        money: 'Money observed: {money}{when}. Known cost of entries meeting their requirements: {cost}{unknownCost}.',
        moneyWhen: ' ({when})',
        unknownCost: ', plus {count} with unknown cost',
        empty: 'The catalog has no training entry for this character.',
        tableLabel: 'Training needs',
        columns: { entry: 'Entry', kind: 'Kind', level: 'Level', cost: 'Cost', state: 'State', benefit: 'Benefit' },
        fixture: 'Fixture',
        levelsAway: ' ({count} away)',
        costUnknown: 'Cost unknown',
        shortBy: 'Short by {amount}',
        notModeled: 'Not modeled',
    },
}, {
    nb: {
        tab: {
            notFound: 'Fant ikke karakteren.',
            blocking: 'Ukjent eller blokkerende',
            title: 'Trening',
            notObservedMoney: 'ikke observert',
            money: 'Observerte penger: {money}{when}. Kjent kostnad for oppføringer som oppfyller kravene: {cost}{unknownCost}.',
            moneyWhen: ' ({when})',
            unknownCost: ', pluss {count} med ukjent kostnad',
            empty: 'Katalogen har ingen treningsoppføring for denne karakteren.',
            tableLabel: 'Treningsbehov',
            columns: { entry: 'Oppføring', kind: 'Type', level: 'Nivå', cost: 'Kostnad', state: 'Status', benefit: 'Gevinst' },
            fixture: 'Testdata',
            levelsAway: ' ({count} unna)',
            costUnknown: 'Kostnad ukjent',
            shortBy: 'Mangler {amount}',
            notModeled: 'Ikke modellert',
        },
    },
});

export type TrainingText = ReturnType<typeof trainingText.forLocale>;
