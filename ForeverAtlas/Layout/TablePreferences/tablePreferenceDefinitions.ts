// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TableId } from './TableId';
import { TablePreferences } from './TablePreferences';

const rowLimits = [25, 50, 100, 200];
export const marketSortKeys = ['itemName', 'askCopper', 'referenceCopper', 'depthNearAskQuantity', 'listings', 'spreadCopper',
    'change24hPercent', 'change7dPercent', 'volatilityPercent', 'observedAt'] as const;

const defineTable = (columnIds: readonly string[], required: readonly string[], sortKeys: readonly string[],
    rowLimit: number, sortBy = '', direction: TablePreferences['direction'] = 'asc') => ({
    columnIds, required, sortKeys,
    rowLimits: rowLimits.includes(rowLimit) ? rowLimits : [...rowLimits, rowLimit],
    defaults: { visibleColumns: columnIds, sortBy, direction, rowLimit },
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
    [TableId.MarketScreener]: defineTable([...marketSortKeys, 'confidence', 'source'],
        ['itemName', 'observedAt', 'confidence', 'source'], marketSortKeys, 200, 'itemName'),
};
