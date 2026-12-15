// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type MarketPresetId = 'belowUsual' | 'movedThisWeek';

export interface MarketPreset {
    id: MarketPresetId;
    /** The server-side sort the preset asks the screener for. */
    sortBy: 'discountPercent' | 'change7dPercent';
    direction: 'asc' | 'desc';
    onlyListed: boolean;
    /** The least discount against the reference, in percent, that the server keeps before paging. */
    minDiscountPercent?: number;
}

export const marketPresets: readonly MarketPreset[] = [
    { id: 'belowUsual', sortBy: 'discountPercent', direction: 'desc', onlyListed: true, minDiscountPercent: 10 },
    { id: 'movedThisWeek', sortBy: 'change7dPercent', direction: 'desc', onlyListed: false },
];

/** A saved view stores a table sort and columns but no discount filter, so only a preset without one can be copied into a view. */
export const canSaveAsView = (preset: MarketPreset) => preset.minDiscountPercent === undefined;
