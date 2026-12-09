// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const restockProfileChangeText = defineTranslations('en', {
    changes: {
        saved: 'Restock profile of {owner} saved',
        putBack: 'Restock profile of {owner} put back as it was',
    },
}, {
    nb: {
        changes: {
            saved: 'Påfyllingsprofilen til {owner} ble lagret',
            putBack: 'Påfyllingsprofilen til {owner} ble satt tilbake slik den var',
        },
    },
});
