// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const addonSetupChangeText = defineTranslations('en', {
    changes: {
        saved: 'Addon setup “{label}” saved',
        removed: 'Addon setup “{label}” removed',
    },
}, {
    nb: {
        changes: {
            saved: 'Tilleggsoppsettet «{label}» ble lagret',
            removed: 'Tilleggsoppsettet «{label}» ble fjernet',
        },
    },
});
