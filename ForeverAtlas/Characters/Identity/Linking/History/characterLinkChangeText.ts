// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const characterLinkChangeText = defineTranslations('en', {
    changes: {
        linked: '{owner} linked to {other}',
        unlinked: 'Link from {owner} to {other} removed',
    },
}, {
    nb: {
        changes: {
            linked: '{owner} ble koblet til {other}',
            unlinked: 'Koblingen fra {owner} til {other} ble fjernet',
        },
    },
});
