// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Snackbar } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { changesText } from './changesText';
import { UndoAvailability } from './UndoAvailability';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing/Listing';
import { ExpectedChange, matchesExpected } from './UndoToast';
import { UndoChanges } from './UndoingGroup/UndoingGroup';

/** Each expected change is paired with its own entry, oldest first; an entry is never used twice. */
const pair = (rows: readonly RecentChangeRow[], changes: readonly ExpectedChange[], after: number): number[] | undefined => {
    const open = rows
        .filter(row => row.id > after && row.undo !== UndoAvailability.undone && (row.undoOf === undefined || row.undoOf === null))
        .sort((a, b) => a.id - b.id);
    const ids: number[] = [];
    for (const change of changes) {
        const found = open.find(row => !ids.includes(row.id) && matchesExpected(row, change));
        if (!found) return undefined;
        ids.push(found.id);
    }
    return ids;
};

/**
 * One "Undo all" toast for a bulk change made with several single-row commands (ADR 0189). Call `mark` before the
 * first command and `expect` with the changes that went through. The toast appears once every one of them is in
 * the recent changes; its Undo reverses all of them together or none.
 */
export const useGroupUndoToast = (workspaceId?: Guid) => {
    const text = useTranslation(changesText);
    const { fill } = useMessageFormat();
    const [result] = RecentChangesInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = UndoChanges.use();
    const [expected, setExpected] = useState<{ changes: ExpectedChange[]; after: number }>();
    const [busy, setBusy] = useState(false);
    const [notice, setNotice] = useState<string>();
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId?.toString());
    const newest = rows.reduce((highest, row) => Math.max(highest, row.id), -1);
    const ids = expected && pair(rows, expected.changes, expected.after);

    const close = () => {
        setExpected(undefined);
        setNotice(undefined);
    };
    const undo = async () => {
        if (!workspaceId || !ids || busy) return;
        setBusy(true);
        try {
            command.workspaceId = workspaceId;
            command.changeIds = ids;
            const outcome = await command.execute();
            setNotice(outcome.isSuccess
                ? fill(text.toast.groupUndone, { count: ids.length })
                : outcome.validationResults?.map(found => found.message).filter(Boolean).join(' ') || text.undoFailed);
        } catch {
            setNotice(text.undoFailed);
        } finally {
            setExpected(undefined);
            setBusy(false);
        }
    };

    const element = (
        <Snackbar
            open={!!ids || !!notice}
            autoHideDuration={15000}
            onClose={(_, reason) => { if (reason !== 'clickaway') close(); }}
            message={notice ?? fill(text.toast.group, { count: ids?.length ?? 0 })}
            action={ids && !notice
                ? <Button color='inherit' size='small' disabled={busy} onClick={() => { void undo(); }}>{text.undoAll}</Button>
                : undefined}
        />
    );

    return {
        /** The newest recorded change right now; changes made after it belong to the bulk step. */
        mark: () => newest,
        expect: (changes: ExpectedChange[], after: number) => {
            setNotice(undefined);
            setExpected(changes.length > 0 ? { changes, after } : undefined);
        },
        element,
    };
};
