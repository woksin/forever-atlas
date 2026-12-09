// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const reputationGoalChangeText = defineTranslations('en', {
    changed: 'Reputation goal for {owner} changed',
}, {
    nb: {
        changed: 'Omdømmemålet for {owner} ble endret',
    },
});

/** How Recent changes words the reputation goal changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'reputation-goal-changed': locale => reputationGoalChangeText.forLocale(locale ?? 'en').changed,
};
