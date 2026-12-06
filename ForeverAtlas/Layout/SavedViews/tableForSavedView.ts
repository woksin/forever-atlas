// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { TableId } from '../TablePreferences/TableId';
import { SavedViewPath } from './SavedViewPath';

export const tableViewParam = 'tableView';

export const tableForSavedView = (path: SavedViewPath, params: URLSearchParams): TableId | undefined => {
    if (path === SavedViewPath.Ledger) return TableId.LedgerStatement;
    if (path === SavedViewPath.Market) return TableId.MarketScreener;
    if (path !== SavedViewPath.Inventory) return undefined;
    const tab = params.get('tab') ?? 'all';
    if (tab === 'totals') return TableId.InventoryTotals;
    if (['all', 'bags', 'bank', 'equipped', 'mail', 'auction'].includes(tab)) return TableId.InventoryHoldings;
    return undefined;
};
