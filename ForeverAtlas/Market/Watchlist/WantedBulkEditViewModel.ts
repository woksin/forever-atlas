// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import type { ApplyWantedBulkEdit } from './BulkEditing/BulkEditing';
import { WantedBulkAction } from './BulkEditing/WantedBulkAction';

/** One wanted item of a confirmed bulk step: who wants it and which item. */
export interface WantedBulkRow {
    ownerId: { toString(): string };
    itemId: number;
}

/** What a confirmed bulk step does: give the items to one character, or take them off the list. */
export interface WantedBulkStep {
    workspaceId: Guid;
    action: 'move' | 'remove';
    /** The character the items move to; a move without one is refused by the server. */
    moveTo?: string;
    rows: readonly WantedBulkRow[];
}

/** Sends one bulk step of the wanted list as a single command, so every item changes or none does. */
export class WantedBulkEditViewModel {
    /** Fills and executes the command; `expect` gets its correlation for the "Undo all" offer. A refusal keeps the server's messages. */
    apply(command: ApplyWantedBulkEdit, { workspaceId, action, moveTo, rows }: WantedBulkStep, failure: string, expect: (correlationIds: string[]) => void) {
        command.workspaceId = workspaceId;
        command.action = action === 'move' ? WantedBulkAction.move : WantedBulkAction.remove;
        command.characterId = action === 'move' && moveTo ? Guid.parse(moveTo) : undefined;
        command.wanted = rows.map(row => ({ ownerId: Guid.parse(row.ownerId.toString()), itemId: row.itemId }));
        return applyBulkEdit(() => command.execute(), failure, expect);
    }
}
