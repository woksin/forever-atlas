// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const isInventoryTotalSummaryValue = (column: string, value: number | string | null | undefined) => {
    if (value == null) return false;
    if (column === 'known' || column === 'transferable' || column === 'available') return true;
    return typeof value === 'number' ? value !== 0 : value.trim() !== '';
};
