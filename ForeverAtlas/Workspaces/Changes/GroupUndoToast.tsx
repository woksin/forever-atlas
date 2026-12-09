// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { toast } from '@cratis/components/Notifications';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { changesText, undoRefusalText } from './changesText';
import { RecentChangeKind } from './RecentChangeKind';
import { UndoAvailability } from './UndoAvailability';
import { RecentChangeRow, RecentChangesInWorkspace } from './Listing/Listing';
import { useUndoToast as useToastOffer } from '../../Design/useUndoToast';
import { UndoChanges } from './UndoingGroup/UndoingGroup';
import { GroupUndoToastViewModel } from './GroupUndoToastViewModel';

const offerMs = 15000;
// How long the entries get to show up before the step is left to Recent changes.
const settleMs = 5000;
const emptyCorrelation = /^[0-]*$/;
const viewModel = new GroupUndoToastViewModel();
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
 * Offers "Undo all" when the exact correlated entries appear. An atomic bulk edit produces one entry; Recent
 * changes is the durable place to undo it if the toast closes or the journal does not catch up in time.
 */
export const useGroupUndoToast = (workspaceId?: Guid) => {
    const text = useTranslation(changesText);
    const { fill } = useMessageFormat();
    const [result] = RecentChangesInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const [command] = UndoChanges.use();
    const [expected, setExpected] = useState<string[]>();
    const [notice, setNotice] = useState<string>();
    const rows = result.data.filter(row => row.workspaceId.toString() === workspaceId?.toString());
    const changes = expected && changesOf(rows, expected);
    const ids = changes?.map(row => row.id);
    const known = !!ids;
    const count = changes?.reduce((total, row) => total + (row.kind === RecentChangeKind.bulkEdit ? row.goalCount : 1), 0) ?? 0;

    // A step whose entries are not all listed in time gets no "Undo all", only the pointer to Recent changes.
    useEffect(() => {
        if (!expected || known) return;
        const timer = setTimeout(() => {
            setExpected(undefined);
            setNotice(text.toast.groupNoUndo);
        }, settleMs);
        return () => clearTimeout(timer);
    }, [expected, known, text.toast.groupNoUndo]);

    const toastOffer = useToastOffer();
    const idsKey = ids?.join(',');

    // The group is offered once its entries are all listed; refusals and the outcome are said in the same toast.
    useEffect(() => {
        if (!workspaceId || !ids || !changes) return;
        const offered = { workspaceId, ids, streamIds: changes.flatMap(row => row.streamId ? [row.streamId] : []), count };
        toastOffer.offer({
            message: fill(text.toast.group, { count }),
            actionLabel: text.undoAll,
            failedMessage: text.undoFailed,
            durationMs: offerMs,
            undo: async () => {
                try {
                    const refusals = await viewModel.undo(command, offered);
                    if (refusals) {
                        return undoRefusalText(refusals, text.refusals, problem => fill(text.undoGroupRefused, { problem })) || text.undoFailed;
                    }
                    setExpected(undefined);
                    toast.success({ title: fill(text.toast.groupUndone, { count: offered.count }) });
                    return undefined;
                } catch {
                    return text.undoFailed;
                }
            },
            onClosed: () => setExpected(undefined),
        });
    }, [idsKey]); // offered once per set of entries, not on every render

    // The "see Recent changes" pointer for a step that could not be matched in time.
    useEffect(() => {
        if (!notice) return;
        toast.info({ title: notice, duration: offerMs });
        setNotice(undefined);
    }, [notice]);

    return {
        /** The correlation IDs of the commands of the step that went through, in the order they ran. */
        expect: (correlationIds: readonly string[]) => {
            setNotice(undefined);
            setExpected(correlationIds.length > 0 ? [...correlationIds] : undefined);
        },
        element: null as ReactNode,
    };
};
