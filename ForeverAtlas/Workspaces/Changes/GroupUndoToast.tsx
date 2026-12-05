// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Snackbar } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { changesText } from './changesText';
import { UndoAvailability } from './UndoAvailability';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing/Listing';
import { UndoChanges } from './UndoingGroup/UndoingGroup';

const offerMs = 15000;
const emptyCorrelation = /^[0-]*$/;
const normalized = (id: { toString(): string } | undefined | null) => id?.toString().toLowerCase() ?? '';

/**
 * The IDs of exactly the recent changes that the commands with these correlation IDs appended, or `undefined`
 * while that is not known. Nothing is matched by kind or row.
 *
 * - A command that recorded nothing (a save that changed nothing) has no entry and adds no ID.
 * - The entries are reduced in stream order, so once the entry of the last command is listed, every earlier
 *   command's entry is listed too, and an earlier command without one is known to have recorded nothing.
 * - Until the last command's entry is listed the set is not known. If that command recorded nothing, it never is,
 *   and no group undo is offered.
 * - A command without a correlation ID, or one with more than one entry, cannot be named exactly: no offer.
 */
export const changeIdsOf = (rows: readonly RecentChangeRow[], correlationIds: readonly string[]): number[] | undefined => {
    const wanted = correlationIds.map(normalized);
    if (wanted.length === 0 || wanted.some(id => emptyCorrelation.test(id)) || new Set(wanted).size !== wanted.length) return undefined;

    const found = wanted.map(id => rows.filter(row => normalized(row.correlationId) === id));
    if (found.some(entries => entries.length > 1) || found[found.length - 1].length === 0) return undefined;

    const entries = found.flat();
    // An entry already undone, or one that is itself an undo, is not part of what this step can take back.
    return entries.some(row => row.undo === UndoAvailability.undone || (row.undoOf !== undefined && row.undoOf !== null))
        ? undefined
        : entries.map(row => row.id);
};

/**
 * One "Undo all" toast for a bulk change made with several single-row commands (ADR 0189). Call `expect` with the
 * correlation IDs of the commands that went through. The toast appears only once the exact changes those commands
 * recorded are known; its Undo reverses all of them together or none. When they cannot be known, there is no toast
 * and the changes stay undoable one by one under Recent changes.
 */
export const useGroupUndoToast = (workspaceId?: Guid) => {
    const text = useTranslation(changesText);
    const { fill } = useMessageFormat();
    const [result] = RecentChangesInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = UndoChanges.use();
    const [expected, setExpected] = useState<string[]>();
    const [busy, setBusy] = useState(false);
    const [notice, setNotice] = useState<string>();
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId?.toString());
    const ids = expected && changeIdsOf(rows, expected);
    const known = !!ids;

    // A set that is still not known after the offer time is dropped, so a late entry cannot raise a stale toast.
    useEffect(() => {
        if (!expected || known) return;
        const timer = setTimeout(() => setExpected(undefined), offerMs);
        return () => clearTimeout(timer);
    }, [expected, known]);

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
            open={known || !!notice}
            autoHideDuration={offerMs}
            onClose={(_, reason) => { if (reason !== 'clickaway') close(); }}
            message={notice ?? fill(text.toast.group, { count: ids?.length ?? 0 })}
            action={ids && !notice
                ? <Button color='inherit' size='small' disabled={busy} onClick={() => { void undo(); }}>{text.undoAll}</Button>
                : undefined}
        />
    );

    return {
        /** The correlation IDs of the commands of the step that went through, in the order they ran. */
        expect: (correlationIds: readonly string[]) => {
            setNotice(undefined);
            setExpected(correlationIds.length > 0 ? [...correlationIds] : undefined);
        },
        element,
    };
};
