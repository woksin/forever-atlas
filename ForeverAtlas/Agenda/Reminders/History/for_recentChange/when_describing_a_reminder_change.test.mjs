// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['reminder-created', 'en', 'Reminder “{label}” created'],
    ['reminder-snoozed', undefined, 'Reminder “{label}” snoozed'],
    ['reminder-completed', 'en', 'Reminder “{label}” closed'],
    ['reminder-advanced', 'en', 'Reminder “{label}” moved to its next occurrence'],
    ['reminder-put-back', 'en', 'Reminder “{label}” put back as it was'],
    ['reminder-removed', 'en', 'Reminder “{label}” removed'],
    ['reminder-character-changed', 'en', 'Reminder «{label}» reassigned'],
    ['reminder-created', 'nb', 'Påminnelsen «{label}» ble opprettet'],
    ['reminder-character-changed', 'nb', 'Påminnelsen «{label}» ble tildelt på nytt'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
