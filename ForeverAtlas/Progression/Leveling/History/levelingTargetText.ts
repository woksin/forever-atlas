// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const levelingTargetText = defineTranslations('en', {
    changes: {
        set: 'Leveling target set for {owner}',
        cleared: 'Leveling target cleared for {owner}',
    },
}, {
    nb: {
        changes: {
            set: 'Nivåmålet for {owner} ble satt',
            cleared: 'Nivåmålet for {owner} ble fjernet',
        },
    },
});
