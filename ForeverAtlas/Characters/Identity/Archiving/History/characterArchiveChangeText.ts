// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const characterArchiveChangeText = defineTranslations('en', {
    changes: {
        archived: '{owner} archived',
        restored: '{owner} restored from the archive',
    },
}, {
    nb: {
        changes: {
            archived: '{owner} ble arkivert',
            restored: '{owner} ble hentet tilbake fra arkivet',
        },
    },
});
