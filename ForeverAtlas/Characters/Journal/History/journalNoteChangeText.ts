// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const journalNoteChangeText = defineTranslations('en', {
    changes: {
        added: 'Journal note added for {owner}',
        edited: 'Journal note edited for {owner}',
        deleted: 'Journal note deleted for {owner}',
        pinChanged: 'Journal note pin changed for {owner}',
        restored: 'Journal note restored for {owner}',
    },
}, {
    nb: {
        changes: {
            added: 'Journalnotat for {owner} ble lagt til',
            edited: 'Journalnotat for {owner} ble redigert',
            deleted: 'Journalnotat for {owner} ble slettet',
            pinChanged: 'Festing av journalnotat for {owner} ble endret',
            restored: 'Journalnotat for {owner} ble gjenopprettet',
        },
    },
});
