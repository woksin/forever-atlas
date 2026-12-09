// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const mailRuleChangeText = defineTranslations('en', {
    defined: 'Mail routing rule “{label}” added',
    updated: 'Mail routing rule “{label}” changed',
    removed: 'Mail routing rule “{label}” removed',
    restored: 'Mail routing rule “{label}” put back',
}, {
    nb: {
        defined: 'Postrutingsregelen «{label}» ble lagt til',
        updated: 'Postrutingsregelen «{label}» ble endret',
        removed: 'Postrutingsregelen «{label}» ble fjernet',
        restored: 'Postrutingsregelen «{label}» ble satt tilbake',
    },
});

/** How Recent changes words the changes to a mail routing rule; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'mail-rule-defined': locale => mailRuleChangeText.forLocale(locale ?? 'en').defined,
    'mail-rule-updated': locale => mailRuleChangeText.forLocale(locale ?? 'en').updated,
    'mail-rule-removed': locale => mailRuleChangeText.forLocale(locale ?? 'en').removed,
    'mail-rule-restored': locale => mailRuleChangeText.forLocale(locale ?? 'en').restored,
};
