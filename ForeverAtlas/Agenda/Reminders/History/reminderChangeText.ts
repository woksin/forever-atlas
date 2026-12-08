// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';

export const reminderChangeText = defineTranslations('en', {
    changes: {
        created: 'Reminder “{label}” created',
        snoozed: 'Reminder “{label}” snoozed',
        completed: 'Reminder “{label}” closed',
        advanced: 'Reminder “{label}” moved to its next occurrence',
        putBack: 'Reminder “{label}” put back as it was',
        removed: 'Reminder “{label}” removed',
        characterChanged: 'Reminder «{label}» reassigned',
    },
}, {
    nb: {
        changes: {
            created: 'Påminnelsen «{label}» ble opprettet',
            snoozed: 'Påminnelsen «{label}» ble utsatt',
            completed: 'Påminnelsen «{label}» ble lukket',
            advanced: 'Påminnelsen «{label}» ble flyttet til neste forekomst',
            putBack: 'Påminnelsen «{label}» ble satt tilbake slik den var',
            removed: 'Påminnelsen «{label}» ble fjernet',
            characterChanged: 'Påminnelsen «{label}» ble tildelt på nytt',
        },
    },
});
