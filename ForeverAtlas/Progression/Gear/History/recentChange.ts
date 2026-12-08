// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { defineTranslations } from '@cratis/arc/localization';
import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';

const gearGoalChangeText = defineTranslations('en', {
    changed: 'Gear goal for {owner} changed',
}, {
    nb: {
        changed: 'Utstyrsmålet for {owner} ble endret',
    },
});

/** How Recent changes words the gear goal changes this slice's own history contributes; the key matches the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'gear-goal-changed': locale => gearGoalChangeText.forLocale(locale ?? 'en').changed,
};
