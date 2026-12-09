// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const sectionSourcePinChangeText = defineTranslations('en', {
    changes: {
        pinned: 'Pinned {label} for {owner} · {section}',
        cleared: 'Cleared the {label} pin for {owner} · {section}',
    },
}, {
    nb: {
        changes: {
            pinned: 'Festet {label} for {owner} · {section}',
            cleared: 'Fjernet festet kilde {label} for {owner} · {section}',
        },
    },
});
