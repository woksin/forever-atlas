// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { undoRefusalText } from './changesText';
import type { UndoChanges } from './UndoingGroup/UndoingGroup';

/** The entries one "Undo all" takes back: their IDs and the streams the undo has to read (ADR 0202). */
export interface OfferedGroupUndo {
    workspaceId: Guid;
    ids: number[];
    streamIds: Guid[];
}

/** What the server answered when it refused; empty when it gave no reason. */
export type GroupUndoRefusals = NonNullable<Parameters<typeof undoRefusalText>[0]>;

/** Sends the undo of one offered group as a single command, so every entry is undone or none is. */
export class GroupUndoToastViewModel {
    /** Fills and executes the command. Resolves with `undefined` when the group was undone, otherwise with the server's refusals; rejects when the command could not be sent. */
    async undo(command: UndoChanges, { workspaceId, ids, streamIds }: OfferedGroupUndo): Promise<GroupUndoRefusals | undefined> {
        command.workspaceId = workspaceId;
        command.changeIds = ids;
        command.streamIds = streamIds;
        const outcome = await command.execute();
        return outcome.isSuccess ? undefined : outcome.validationResults ?? [];
    }
}
