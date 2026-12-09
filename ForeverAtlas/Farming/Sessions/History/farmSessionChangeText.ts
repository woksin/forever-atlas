// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const farmSessionChangeText = defineTranslations('en', {
    changes: {
        noteAdded: 'Farming session note added',
        noteRemoved: 'Farming session note removed',
        routeChanged: 'Farm route link changed for {owner}',
    },
}, {
    nb: {
        changes: {
            noteAdded: 'Øktnotatet ble lagt til',
            noteRemoved: 'Øktnotatet ble fjernet',
            routeChanged: 'Farmrutelenken for {owner} ble endret',
        },
    },
});
