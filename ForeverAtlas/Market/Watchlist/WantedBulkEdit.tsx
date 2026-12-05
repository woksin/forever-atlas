// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Typography } from '@mui/material';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, BulkStep, maxBulkChanges, runBulkSteps } from '../../Design/BulkEdit/bulkEdit';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { ItemNames, itemName } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { RecentChangeKind } from '../../Workspaces/Changes/RecentChangeKind';
import { ExpectedChange } from '../../Workspaces/Changes/UndoToast';
import { WantedItemStatus } from './ListingWantedItems/ListingWantedItems';
import { RemoveWantedItem } from './RemovingWantedItem/RemovingWantedItem';
import { SetWantedItem } from './SettingWantedItem/SettingWantedItem';
import { wantedText } from './wantedText';

type Action = 'move' | 'remove';
type Planned = BulkPreviewRow & { row: WantedItemStatus };

interface WantedBulkEditProps {
    workspaceId: Guid;
    rows: readonly WantedItemStatus[];
    names: ItemNames;
    selection: BulkSelection;
    /** Called after anything was saved, so an open edit form for a changed entry can be closed. */
    onApplied: () => void;
}

/**
 * Bulk changes to the ticked wanted items: move them to another character, or remove them. A move is the existing
 * "save for the new owner" followed by "remove from the old owner"; the whole step gets one Undo (ADR 0189).
 */
export const WantedBulkEdit = ({ workspaceId, rows, names, selection, onApplied }: WantedBulkEditProps) => {
    const text = useTranslation(wantedText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId.toString());
    const [set] = SetWantedItem.use();
    const [remove] = RemoveWantedItem.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    const [target, setTarget] = useState<string[]>([]);

    const selected = rows.filter(row => selection.has(row.id));
    const ownerOf = (row: WantedItemStatus) => row.ownerName ?? text.retired;
    const item = (row: WantedItemStatus) => itemName(row.wanted.itemId, names);
    const base = (row: WantedItemStatus) => ({
        row, key: row.id, label: format.fill(text.bulk.rowLabel, { item: item(row), owner: ownerOf(row) }), before: ownerOf(row),
    });

    const moveRows = (): Planned[] => {
        const to = target[0];
        const toName = to ? characters.nameOf(to) : '';
        const moving = new Set<number>();
        return selected.map(row => {
            const { ownerId, itemId } = row.wanted;
            const skip = !to ? undefined
                : ownerId.toString() === to ? text.bulk.sameOwner
                : rows.some(other => other.wanted.itemId === itemId && other.wanted.ownerId.toString() === to) ? format.fill(text.bulk.alreadyWanted, { owner: toName })
                : moving.has(itemId) ? text.bulk.sameItemTwice : undefined;
            if (to && !skip) moving.add(itemId);
            return { ...base(row), after: toName, skip };
        });
    };
    const planned = !action ? [] : action === 'move' ? moveRows() : selected.map((row): Planned => ({ ...base(row), after: text.bulk.removed }));

    const removeStep = (row: WantedItemStatus): BulkStep<ExpectedChange> => {
        const { ownerId, itemId } = row.wanted;
        return {
            label: format.fill(text.bulk.removeStep, { item: item(row), owner: ownerOf(row) }),
            tag: { kind: RecentChangeKind.wantedItemRemoved, ownerId, itemId },
            run: () => {
                remove.workspaceId = workspaceId;
                remove.ownerId = ownerId;
                remove.itemId = itemId;
                return remove.execute();
            },
        };
    };
    // The entry is saved for the new owner before it is removed from the old one, so a refusal never loses it.
    const moveSteps = (row: WantedItemStatus): BulkStep<ExpectedChange>[] => {
        const { itemId, targetCopper, note } = row.wanted;
        const ownerId = Guid.parse(target[0]);
        return [{
            label: format.fill(text.bulk.moveStep, { item: item(row), owner: characters.nameOf(target[0]) }),
            tag: { kind: RecentChangeKind.wantedItemAdded, ownerId, itemId },
            run: () => {
                set.workspaceId = workspaceId;
                set.ownerId = ownerId as typeof set.ownerId;
                set.itemId = itemId;
                set.targetCopper = targetCopper as typeof set.targetCopper;
                set.note = note as typeof set.note;
                return set.execute();
            },
        }, removeStep(row)];
    };

    const apply = async () => {
        const changing = planned.filter(entry => !entry.skip).map(entry => entry.row);
        const after = undoToast.mark();
        const outcome = await runBulkSteps(action === 'move' ? changing.flatMap(moveSteps) : changing.map(removeStep), text.bulk.failed);
        undoToast.expect(outcome.tags, after);
        return outcome;
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (!applied) return;
        selection.clear();
        onApplied();
    };

    return <>
        <BulkEditBar count={selected.length} onClear={selection.clear}>
            <Button size='small' variant='outlined' onClick={() => setAction('move')}>{text.bulk.move}</Button>
            <Button size='small' variant='outlined' onClick={() => setAction('remove')}>{text.bulk.remove}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={action === 'move' ? text.bulk.moveTitle : text.bulk.removeTitle} rows={planned} undoable
                maxRows={action === 'move' ? Math.floor(maxBulkChanges / 2) : maxBulkChanges}
                ready={action === 'remove' || target.length > 0} onApply={apply} onClose={close}>
                {action === 'move' && <>
                    <Typography variant='body2' color='text.secondary'>{text.bulk.moveHelp}</Typography>
                    <BulkCharacterSelect characters={characters} value={target} onChange={setTarget} />
                </>}
            </BulkEditDialog>
        )}
        {undoToast.element}
    </>;
};
