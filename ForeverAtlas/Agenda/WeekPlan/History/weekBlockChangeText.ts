// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const weekBlockChangeText = defineTranslations('en', {
    changes: {
        placed: 'Week block “{label}” placed',
        moved: 'Week block “{label}” moved',
        removed: 'Week block “{label}” removed',
        restored: 'Week block “{label}” put back',
    },
}, {
    nb: {
        changes: {
            placed: 'Ukeblokken «{label}» ble lagt inn',
            moved: 'Ukeblokken «{label}» ble flyttet',
            removed: 'Ukeblokken «{label}» ble fjernet',
            restored: 'Ukeblokken «{label}» ble satt tilbake',
        },
    },
});
