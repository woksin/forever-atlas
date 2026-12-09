// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const goalChangeText = defineTranslations('en', {
    changes: {
        defined: 'Goal “{name}” defined',
        renamed: 'Goal “{prior}” renamed to “{name}”',
        edited: 'Goal “{name}” edited (target or owners)',
        deadlineChanged: 'Goal “{name}” edited, including its deadline',
        linked: 'Goal “{name}” moved or its dependencies changed',
        markedDone: 'Goal “{name}” marked done',
        markCleared: 'Done mark cleared on goal “{name}”',
        archived: 'Goal “{name}” archived ({count} goals in all)',
        restored: 'Goal “{name}” restored',
        goldGoalChanged: 'Gold goal «{label}» changed',
        collectionGoalChanged: 'Collection goal for {item} changed',
    },
}, {
    nb: {
        changes: {
            defined: 'Målet «{name}» ble opprettet',
            renamed: 'Målet «{prior}» fikk navnet «{name}»',
            edited: 'Målet «{name}» ble endret (mål eller eiere)',
            deadlineChanged: 'Målet «{name}» ble endret, også fristen',
            linked: 'Målet «{name}» ble flyttet eller fikk endret avhengigheter',
            markedDone: 'Målet «{name}» ble merket som ferdig',
            markCleared: 'Ferdigmerket ble fjernet fra målet «{name}»',
            archived: 'Målet «{name}» ble arkivert ({count} mål i alt)',
            restored: 'Målet «{name}» ble gjenopprettet',
            goldGoalChanged: 'Gullmålet «{label}» ble endret',
            collectionGoalChanged: 'Samlingsmålet for {item} ble endret',
        },
    },
});
