// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { WantedItemStatus } from './ListingWantedItems/ListingWantedItems';
import type { RemoveWantedItem } from './RemovingWantedItem/RemovingWantedItem';

/** What removing a wanted item needs from the view: the command, the confirmation question and the undo offer. */
export interface RemoveContext {
    workspaceId: Guid;
    command: RemoveWantedItem;
    confirmed: () => Promise<boolean>;
    undoToast: { expectRemoval: (ownerId: RemoveWantedItem['ownerId'], itemId: RemoveWantedItem['itemId']) => void; cancel: () => void };
}

/** Which wanted item is being edited, whether the last save went through, and the confirmed removal of an item. */
export class WantedPanelViewModel {
    editing: WantedItemStatus | undefined = undefined;
    formRevision = 0;
    saved = false;
    busy = false;
    removeFailed = false;

    edit(row: WantedItemStatus) {
        this.saved = false;
        this.editing = row;
    }

    stopEditing() {
        this.editing = undefined;
    }

    finishEditing() {
        this.editing = undefined;
        this.formRevision += 1;
        this.saved = true;
    }

    async remove(row: WantedItemStatus, { workspaceId, command, confirmed, undoToast }: RemoveContext) {
        if (this.busy) return;
        this.busy = true;
        this.removeFailed = false;
        try {
            if (!await confirmed()) return;
            command.workspaceId = workspaceId;
            command.ownerId = row.wanted.ownerId;
            command.itemId = row.wanted.itemId;
            undoToast.expectRemoval(row.wanted.ownerId, row.wanted.itemId);
            const result = await command.execute();
            if (!result.isSuccess) {
                undoToast.cancel();
                this.removeFailed = true;
            } else if (this.editing?.id === row.id) this.editing = undefined;
        } catch {
            undoToast.cancel();
            this.removeFailed = true;
        } finally {
            this.busy = false;
        }
    }
}
