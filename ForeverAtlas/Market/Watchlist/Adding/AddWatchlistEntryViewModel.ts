// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SetCommandValues } from '@cratis/arc.react/commands';
import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import type { ItemPasteValue } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { AddWatchlistItem, IAddWatchlistItem } from './Adding';

/** Adds the pasted item to a market's watchlist unless it is already there. */
@injectable()
export class AddWatchlistEntryViewModel {
    entry: ItemPasteValue = { text: '' };
    readonly feedback: CommandFeedback = idleFeedback();

    get busy() {
        return this.feedback.busy;
    }

    setEntry(entry: ItemPasteValue) {
        this.entry = entry;
    }

    alreadyWatched(watchedIds: ReadonlySet<number>) {
        const itemId = this.entry.item?.itemId;
        return itemId !== undefined && watchedIds.has(itemId);
    }

    async add(command: AddWatchlistItem, setValues: SetCommandValues<IAddWatchlistItem>, workspaceId: Guid, marketKey: string, watchedIds: ReadonlySet<number>, failure: string) {
        const itemId = this.entry.item?.itemId;
        if (itemId === undefined || this.alreadyWatched(watchedIds) || this.busy) return;
        const saved = await performCommand(this.feedback, () => {
            setValues({ workspaceId, marketKey, itemId });
            return command.execute();
        }, failure);
        if (saved) this.entry = { text: '' };
    }
}
