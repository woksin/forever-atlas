// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const gdkpHistoryText = defineTranslations('en', {
    changes: {
        recorded: 'GDKP entry for “{label}” recorded',
        revised: 'GDKP entry for “{label}” revised',
        voided: 'GDKP entry for “{label}” voided',
        unvoided: 'GDKP entry for “{label}” restored',
    },
}, {
    nb: {
        changes: {
            recorded: 'GDKP-oppføringen for «{label}» ble registrert',
            revised: 'GDKP-oppføringen for «{label}» ble endret',
            voided: 'GDKP-oppføringen for «{label}» ble annullert',
            unvoided: 'GDKP-oppføringen for «{label}» ble gjenopprettet',
        },
    },
});
