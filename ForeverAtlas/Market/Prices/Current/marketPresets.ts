// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The fields of a screener row that the presets read. */
export interface PresetRow {
    askCopper?: number | null;
    referenceCopper?: number | null;
}

export type MarketPresetId = 'belowUsual' | 'movedThisWeek';

export interface MarketPreset {
    id: MarketPresetId;
    /** The server-side sort the preset asks the screener for. */
    sortBy: 'spreadCopper' | 'change7dPercent';
    direction: 'asc' | 'desc';
    onlyListed: boolean;
    /** Narrows the loaded rows. Only a preset without a filter can be saved as a view, because a saved view stores no row filter. */
    keep?: (row: PresetRow) => boolean;
    /** Orders the kept rows, largest first. */
    rank?: (row: PresetRow) => number;
}

/** How far under the reference an ask must be, as a share of the reference. */
export const belowUsualShare = 0.1;
/** Rows a filtering preset reads, the screener's largest page. */
export const filteredPresetRows = 200;

/** The discount of the ask against the reference. A row without a priced reference or ask has none. */
export const discount = (row: PresetRow) => {
    const { askCopper: ask, referenceCopper: reference } = row;
    return ask != null && reference != null && ask > 0 && reference > 0 ? (reference - ask) / reference : undefined;
};

export const marketPresets: readonly MarketPreset[] = [
    {
        id: 'belowUsual', sortBy: 'spreadCopper', direction: 'desc', onlyListed: true,
        keep: row => (discount(row) ?? 0) >= belowUsualShare,
        rank: row => discount(row) ?? 0,
    },
    { id: 'movedThisWeek', sortBy: 'change7dPercent', direction: 'desc', onlyListed: false },
];

/** Applies a preset's filter and order to rows already loaded. A preset without a filter leaves the server order. */
export const applyPreset = <T extends PresetRow>(preset: MarketPreset | undefined, rows: T[]): T[] => {
    if (!preset?.keep) return rows;
    const rank = preset.rank;
    const kept = rows.filter(row => preset.keep!(row));
    return rank ? [...kept].sort((left, right) => rank(right) - rank(left)) : kept;
};

export const canSaveAsView = (preset: MarketPreset) => !preset.keep;
