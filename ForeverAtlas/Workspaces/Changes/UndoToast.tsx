// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useUndoToast as useToastOffer } from '../../Design/useUndoToast';
import { changesText } from './changesText';
import { RecentChangeKind } from './RecentChangeKind';
import { UndoAvailability } from './UndoAvailability';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing/Listing';
import { useUndoChange } from './useUndoChange';

type Id = { toString(): string };

/** The change a screen is about to make, so the toast can find it in the recent changes once it is recorded. */
export interface ExpectedChange {
    kind: RecentChangeKind;
    goalId?: Id;
    ownerId?: Id;
    itemId?: number;
}

const matches = (row: RecentChangeRow, expected: ExpectedChange) =>
    row.kind === expected.kind
    && (expected.goalId === undefined || row.goalId?.toString() === expected.goalId.toString())
    && (expected.ownerId === undefined || row.ownerId?.toString() === expected.ownerId.toString())
    && (expected.itemId === undefined || row.itemId === expected.itemId);

/**
 * An "Undo" toast for a change the screen just made. Call `expect` before running the command and `cancel` when
 * the command is refused. The toast appears when the change shows up in the recent changes and stays for a short
 * while; the Recent changes list in Settings offers the same undo afterwards.
 */
export const useUndoToast = (workspaceId?: Guid) => {
    const text = useTranslation(changesText);
    const [result] = RecentChangesInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const undoing = useUndoChange(workspaceId);
    const [expected, setExpected] = useState<{ change: ExpectedChange; after: number }>();
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId?.toString());
    const newest = rows.reduce((highest, row) => Math.max(highest, row.id), -1);
    const found = expected && rows.find(row =>
        row.id > expected.after && row.undo === UndoAvailability.available && matches(row, expected.change));

    const toastOffer = useToastOffer();
    const cancel = () => setExpected(undefined);
    const expect = (change: ExpectedChange) => {
        undoing.clear();
        setExpected({ change, after: newest });
    };
    const message = found?.kind === RecentChangeKind.goalArchived ? text.toast.goalArchived
        : found?.kind === RecentChangeKind.wantedItemRemoved ? text.toast.wantedItemRemoved
        : text.toast.changed;
    const foundId = found?.id;

    // One toast per recorded change; its Undo runs the undo command and the toast says why when it is refused.
    useEffect(() => {
        if (!found) return;
        const { id, streamId } = found;
        toastOffer.offer({
            message,
            actionLabel: text.undo,
            failedMessage: text.undoFailed,
            durationMs: 10000,
            undo: async () => {
                const refusal = await undoing.attempt(id, streamId);
                if (!refusal) cancel();
                return refusal;
            },
            onClosed: cancel,
        });
    }, [foundId]); // offered once per recorded change, not on every render

    return { expect, cancel, element: null as ReactNode };
};
