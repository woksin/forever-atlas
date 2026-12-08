// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { AddWatchlistItem } from './Adding/Adding';
import type { RemoveWatchlistItem } from './Removing/Removing';

/** Adds an item to the watchlist or removes it, and remembers whether the last attempt was refused. */
@injectable()
export class WatchToggleViewModel {
    busy = false;
    failed = false;

    async toggle(add: AddWatchlistItem, remove: RemoveWatchlistItem, isWatched: boolean, workspaceId: string, marketKey: string, itemId: number) {
        this.busy = true;
        this.failed = false;
        try {
            const command = isWatched ? remove : add;
            command.workspaceId = Guid.parse(workspaceId);
            command.marketKey = marketKey;
            command.itemId = itemId;
            const result = await command.execute();
            if (!result.isSuccess) this.failed = true;
        } catch {
            this.failed = true;
        } finally {
            this.busy = false;
        }
    }
}
