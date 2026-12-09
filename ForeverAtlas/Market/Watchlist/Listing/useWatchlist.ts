// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { WatchlistInMarket } from './Listing';
import { WatchedItem } from '../../WatchedItem';

/** Live watchlist of a workspace in one market scope. Empty until both are known. */
export const useWatchlist = (workspaceId: string | undefined, marketKey: string | undefined): WatchedItem[] => {
    const ready = !!workspaceId && !!marketKey;
    const [result] = WatchlistInMarket.when(ready).use(ready ? { workspaceId: Guid.parse(workspaceId), marketKey } : undefined);
    return result.data.map(entry => ({ itemId: entry.itemId, alertBelowCopper: entry.alertBelowCopper, alertAboveCopper: entry.alertAboveCopper }));
};
