// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { weekBlockChangeText } from './weekBlockChangeText.ts';

const changes = (locale: string | undefined) => weekBlockChangeText.forLocale(locale ?? 'en').changes;

/** How Recent changes words the week block changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'week-block-placed': locale => changes(locale).placed,
    'week-block-moved': locale => changes(locale).moved,
    'week-block-removed': locale => changes(locale).removed,
    'week-block-restored': locale => changes(locale).restored,
};
