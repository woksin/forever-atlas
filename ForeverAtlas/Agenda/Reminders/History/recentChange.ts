// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { reminderChangeText } from './reminderChangeText.ts';

const changes = (locale: string | undefined) => reminderChangeText.forLocale(locale ?? 'en').changes;

/** How Recent changes words the reminder changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'reminder-created': locale => changes(locale).created,
    'reminder-snoozed': locale => changes(locale).snoozed,
    'reminder-completed': locale => changes(locale).completed,
    'reminder-advanced': locale => changes(locale).advanced,
    'reminder-put-back': locale => changes(locale).putBack,
    'reminder-removed': locale => changes(locale).removed,
    'reminder-character-changed': locale => changes(locale).characterChanged,
};
