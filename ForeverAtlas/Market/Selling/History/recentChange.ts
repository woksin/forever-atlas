// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RecentChangeDescriptions } from '../../../Workspaces/Changes/Listing/describeRecentChange.ts';
import { sellSettingsHistoryText } from './sellSettingsHistoryText.ts';

const changes = (locale: string | undefined) => sellSettingsHistoryText.forLocale(locale ?? 'en').changes;

/** How Recent changes words the sell settings changes this slice's own history contributes; the keys match the server's. */
export const recentChangeDescriptions: RecentChangeDescriptions = {
    'sell-keep-added': locale => changes(locale).keepAdded,
    'sell-keep-removed': locale => changes(locale).keepRemoved,
    'auction-posting-rule-changed': locale => changes(locale).postingRuleChanged,
    'auction-fee-assumptions-changed': locale => changes(locale).assumptionsChanged,
};
