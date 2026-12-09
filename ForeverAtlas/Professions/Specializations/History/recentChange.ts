// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const specializationChangeText = defineTranslations('en', {
    recorded: '{owner}: {label} specialization note saved',
    cleared: '{owner}: {label} specialization note cleared',
}, {
    nb: {
        recorded: '{owner}: spesialiseringsnotat for {label} lagret',
        cleared: '{owner}: spesialiseringsnotat for {label} fjernet',
    },
});

/** How Recent changes words the specialization note changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'profession-specialization-recorded': locale => specializationChangeText.forLocale(locale ?? 'en').recorded,
    'profession-specialization-cleared': locale => specializationChangeText.forLocale(locale ?? 'en').cleared,
};
