// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const placeNoteChangeText = defineTranslations('en', {
    changes: {
        added: 'Place note in “{label}” added',
        edited: 'Place note in “{label}” edited',
        removed: 'Place note in “{label}” removed',
        restored: 'Place note in “{label}” restored',
    },
}, {
    nb: {
        changes: {
            added: 'Stedsnotatet i «{label}» ble lagt til',
            edited: 'Stedsnotatet i «{label}» ble endret',
            removed: 'Stedsnotatet i «{label}» ble fjernet',
            restored: 'Stedsnotatet i «{label}» ble gjenopprettet',
        },
    },
});
