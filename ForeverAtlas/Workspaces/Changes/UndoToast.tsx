// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Snackbar } from '@mui/material';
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

/** Whether a recent change is the one a screen said it was about to make. */
export const matchesExpected = (row: RecentChangeRow, expected: ExpectedChange) =>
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
        row.id > expected.after && row.undo === UndoAvailability.available && matchesExpected(row, expected.change));

    const cancel = () => setExpected(undefined);
    const expect = (change: ExpectedChange) => {
        undoing.clear();
        setExpected({ change, after: newest });
    };
    const close = () => {
        cancel();
        undoing.clear();
    };
    const message = undoing.error ?? (found?.kind === RecentChangeKind.goalArchived ? text.toast.goalArchived
        : found?.kind === RecentChangeKind.wantedItemRemoved ? text.toast.wantedItemRemoved
        : text.toast.changed);

    const element = (
        <Snackbar
            open={!!found || !!undoing.error}
            autoHideDuration={10000}
            onClose={(_, reason) => { if (reason !== 'clickaway') close(); }}
            message={message}
            action={found && !undoing.error
                ? <Button color='inherit' size='small' disabled={undoing.busy}
                    onClick={() => { void undoing.undo(found.id).then(done => { if (done) cancel(); }); }}>{text.undo}</Button>
                : undefined}
        />
    );

    return { expect, cancel, element };
};
