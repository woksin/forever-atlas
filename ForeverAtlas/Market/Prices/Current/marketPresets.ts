// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type MarketPresetId = 'belowUsual' | 'movedThisWeek' | 'sellsFast' | 'ownCraftsThatSell';

export interface MarketPreset {
    id: MarketPresetId;
    /** The server-side sort the preset asks the screener for. */
    sortBy: 'discountPercent' | 'change7dPercent' | 'itemName';
    direction: 'asc' | 'desc';
    onlyListed: boolean;
    /** The least discount against the reference, in percent, that the server keeps before paging. */
    minDiscountPercent?: number;
    minSellThroughPercent?: number;
    ownCraftOutputsOnly?: boolean;
}

export const marketPresets: readonly MarketPreset[] = [
    { id: 'belowUsual', sortBy: 'discountPercent', direction: 'desc', onlyListed: true, minDiscountPercent: 10 },
    { id: 'movedThisWeek', sortBy: 'change7dPercent', direction: 'desc', onlyListed: false },
    { id: 'sellsFast', sortBy: 'itemName', direction: 'asc', onlyListed: false, minSellThroughPercent: 60 },
    { id: 'ownCraftsThatSell', sortBy: 'itemName', direction: 'asc', onlyListed: false, ownCraftOutputsOnly: true },
];

export const marketPresetFilters = (preset?: MarketPreset) => ({
    minDiscountPercent: preset?.minDiscountPercent,
    minSellThroughPercent: preset?.minSellThroughPercent,
    ownCraftOutputsOnly: preset?.ownCraftOutputsOnly,
});

export const hasSellingFilter = (preset?: MarketPreset) => preset?.minSellThroughPercent !== undefined || !!preset?.ownCraftOutputsOnly;

/** A saved view stores a table sort and columns but not the server-side filters of a preset. */
export const canSaveAsView = (preset: MarketPreset) => preset.minDiscountPercent === undefined &&
    !hasSellingFilter(preset);
