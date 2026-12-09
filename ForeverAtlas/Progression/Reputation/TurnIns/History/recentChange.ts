// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const turnInChangeText = defineTranslations('en', {
    saved: 'Reputation turn-in recipe saved: {label}',
    removed: 'Reputation turn-in recipe removed: {label}',
}, {
    nb: {
        saved: 'Oppskrift for omdømmeinnlevering lagret: {label}',
        removed: 'Oppskrift for omdømmeinnlevering fjernet: {label}',
    },
});

/** How Recent changes words the turn-in recipe changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'reputation-turn-in-saved': locale => turnInChangeText.forLocale(locale ?? 'en').saved,
    'reputation-turn-in-removed': locale => turnInChangeText.forLocale(locale ?? 'en').removed,
};
