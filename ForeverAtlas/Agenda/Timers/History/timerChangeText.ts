// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const timerChangeText = defineTranslations('en', {
    changes: {
        redated: 'Timer “{label}” re-dated',
        dismissed: 'Timer “{label}” dismissed',
    },
}, {
    nb: {
        changes: {
            redated: 'Ny dato for tidtakeren «{label}»',
            dismissed: 'Tidtakeren «{label}» ble fjernet',
        },
    },
});
