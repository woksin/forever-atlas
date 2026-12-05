// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { MarketOption } from '../../MarketOption';
import { WatchedItem } from '../../WatchedItem';
import { WantedItemsInWorkspace } from './ListingWantedItems';

export const useWantedItems = (workspaceId?: Guid) => {
    const [result] = WantedItemsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId?.toString());
    return { result, rows };
};

/** Open wanted items join this view only; real watch entries keep their alert thresholds and toggle state. */
export const useScreenerWatchlist = (watchlist: WatchedItem[], workspace?: { id: Guid; isDemo: boolean }, market?: MarketOption): WatchedItem[] => {
    const { rows } = useWantedItems(workspace?.isDemo === market?.isFixture ? workspace?.id : undefined);
    const items = new Map(watchlist.map(item => [item.itemId, item]));
    for (const row of rows) {
        if (!row.ownerIsActive || row.heldObserved || row.ownerMarket !== market?.key) continue;
        const itemId = row.wanted.itemId;
        if (!items.has(itemId)) items.set(itemId, { itemId });
    }
    return [...items.values()];
};
