// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

/** Accessible names for the Professions screens. The visible copy of these screens is not yet localized. */
export const professionsText = defineTranslations('en', {
    aria: {
        markKnown: 'Mark {recipe} as known',
        recordCooldown: 'Record ready time for {group}, {character}',
        saveCooldown: 'Save ready time for {group}, {character}',
        cancelCooldown: 'Cancel recording for {group}, {character}',
    },
}, {
    nb: {
        aria: {
            markKnown: 'Marker {recipe} som kjent',
            recordCooldown: 'Registrer klartid for {group}, {character}',
            saveCooldown: 'Lagre klartid for {group}, {character}',
            cancelCooldown: 'Avbryt registrering for {group}, {character}',
        },
    },
});
