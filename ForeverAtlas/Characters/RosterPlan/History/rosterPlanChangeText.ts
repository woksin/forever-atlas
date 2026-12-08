// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const rosterPlanChangeText = defineTranslations('en', {
    changes: {
        set: 'Roster plan saved for {owner}',
        cleared: 'Roster plan cleared for {owner}',
    },
}, {
    nb: {
        changes: {
            set: 'Rolle- og yrkesplanen til {owner} ble lagret',
            cleared: 'Rolle- og yrkesplanen til {owner} ble tømt',
        },
    },
});
