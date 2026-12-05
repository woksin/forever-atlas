// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MissingDataPolicy } from './MissingDataPolicy';

export const policyLabels: Record<MissingDataPolicy, string> = {
    [MissingDataPolicy.excludeAndRenormalise]: 'Exclude missing items and renormalise the weights',
    [MissingDataPolicy.suppressPoint]: 'Suppress the point unless every item has a price',
};

export const policyExplanations: Record<MissingDataPolicy, string> = {
    [MissingDataPolicy.excludeAndRenormalise]: 'An item without a usable price that day is left out and the weights of the other items are scaled to sum to one. A point is suppressed when the remaining items carry less than half of the basket weight.',
    [MissingDataPolicy.suppressPoint]: 'A point is published only when every item has a usable price that day.',
};

export const asksNotSalesLabel = 'Lowest listed asking prices, not completed sales. A missing or stale price is never treated as zero.';

export const percentOf = (share: number): string => `${Math.round(share * 100)}%`;
