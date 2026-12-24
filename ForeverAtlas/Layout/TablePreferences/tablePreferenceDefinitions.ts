// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TableId } from './TableId';
import { TablePreferences } from './TablePreferences';

const rowLimits = [25, 50, 100, 200];
export const marketSortKeys = ['itemName', 'askCopper', 'referenceCopper', 'depthNearAskQuantity', 'listings', 'spreadCopper',
    'change24hPercent', 'change7dPercent', 'volatilityPercent', 'observedAt'] as const;

const marketColumns = [...marketSortKeys, 'confidence', 'source'];
/** Left to the column chooser so that Age fits without scrolling sideways; a saved choice still wins. */
const marketHiddenByDefault = ['depthNearAskQuantity', 'spreadCopper', 'change7dPercent', 'volatilityPercent'];

const defineTable = (columnIds: readonly string[], required: readonly string[], sortKeys: readonly string[],
    rowLimit: number, sortBy = '', direction: TablePreferences['direction'] = 'asc', visibleColumns = columnIds) => ({
    columnIds, required, sortKeys,
    rowLimits: rowLimits.includes(rowLimit) ? rowLimits : [...rowLimits, rowLimit],
    defaults: { visibleColumns, sortBy, direction, rowLimit },
});

export const tablePreferenceDefinitions = {
    [TableId.InventoryHoldings]: defineTable(
        ['item', 'itemId', 'character', 'location', 'quantity', 'stacks', 'binding', 'transferable', 'listing', 'state', 'observedAt'],
        ['item', 'state', 'observedAt'], ['itemId', 'character', 'quantity', 'observedAt'], 100),
    [TableId.InventoryTotals]: defineTable(
        ['item', 'known', 'stale', 'transferable', 'equipped', 'mail', 'mailbox', 'listed', 'recoverable', 'reserve', 'earmark', 'available', 'holders'],
        ['item'], ['known', 'available', 'holders'], 100),
    [TableId.LedgerStatement]: defineTable(['at', 'character', 'category', 'description', 'origin', 'amount', 'actions'],
        ['at', 'origin', 'actions'], ['at', 'character', 'category', 'amount'], 500, 'at', 'desc'),
    [TableId.MarketScreener]: defineTable(marketColumns,
        ['itemName', 'observedAt', 'confidence', 'source'], marketSortKeys, 200, 'itemName', 'asc',
        marketColumns.filter(column => !marketHiddenByDefault.includes(column))),
};
