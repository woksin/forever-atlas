// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Snackbar } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { changesText, undoRefusalText } from './changesText';
import { UndoAvailability } from './UndoAvailability';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing/Listing';
import { UndoChanges } from './UndoingGroup/UndoingGroup';

const offerMs = 15000;
// How long the entries get to show up before the step is left to Recent changes.
const settleMs = 5000;
const emptyCorrelation = /^[0-]*$/;
const normalized = (id: { toString(): string } | undefined | null) => id?.toString().toLowerCase() ?? '';

/**
 * The IDs of the recent changes that the commands with these correlation IDs appended, or `undefined` unless every
 * one of those commands has exactly one listed entry with its correlation ID. Nothing is matched by kind or row,
 * and nothing is inferred about a command without an entry: whatever the reason (it recorded nothing, or its entry
 * is no longer listed), there is then no group to offer.
 */
export const changeIdsOf = (rows: readonly RecentChangeRow[], correlationIds: readonly string[]): number[] | undefined =>
    changesOf(rows, correlationIds)?.map(row => row.id);

/** The listed entries behind `changeIdsOf`; their stream IDs name the streams the undo has to read (ADR 0202). */
const changesOf = (rows: readonly RecentChangeRow[], correlationIds: readonly string[]): RecentChangeRow[] | undefined => {
    const wanted = correlationIds.map(normalized);
    if (wanted.length === 0 || wanted.some(id => emptyCorrelation.test(id)) || new Set(wanted).size !== wanted.length) return undefined;

    const found = wanted.map(id => rows.filter(row => normalized(row.correlationId) === id));
    if (found.some(entries => entries.length !== 1)) return undefined;

    const entries = found.flat();
    // An entry already undone, or one that is itself an undo, is not part of what this step can take back.
    return entries.some(row => row.undo === UndoAvailability.undone || (row.undoOf !== undefined && row.undoOf !== null))
        ? undefined
        : entries;
};

/**
 * One "Undo all" toast for a bulk change made with several single-row commands (ADR 0189). Call `expect` with the
 * correlation IDs of the commands that went through. The toast appears only once the exact changes those commands
 * recorded are all listed; its Undo reverses all of them together or none. When any of them has no entry, there is
 * no "Undo all": a notice points to Recent changes, where the changes can be undone one by one.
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
    const changes = expected && changesOf(rows, expected);
    const ids = changes?.map(row => row.id);
    const known = !!ids;

    // A step whose entries are not all listed in time gets no "Undo all", only the pointer to Recent changes.
    useEffect(() => {
        if (!expected || known) return;
        const timer = setTimeout(() => {
            setExpected(undefined);
            setNotice(text.toast.groupNoUndo);
        }, settleMs);
        return () => clearTimeout(timer);
    }, [expected, known, text.toast.groupNoUndo]);

    const close = () => {
        setExpected(undefined);
        setNotice(undefined);
    };
    const undo = async () => {
        if (!workspaceId || !ids || !changes || busy) return;
        setBusy(true);
        try {
            command.workspaceId = workspaceId;
            command.changeIds = ids;
            command.streamIds = changes.flatMap(row => row.streamId ? [row.streamId] : []);
            const outcome = await command.execute();
            setNotice(outcome.isSuccess
                ? fill(text.toast.groupUndone, { count: ids.length })
                : undoRefusalText(outcome.validationResults, text.refusals, problem => fill(text.undoGroupRefused, { problem })) || text.undoFailed);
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
