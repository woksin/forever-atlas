// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, maxBulkChanges } from '../../Design/BulkEdit/bulkEdit';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { ItemNames, itemName } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { ApplyWantedBulkEdit } from './BulkEditing/BulkEditing';
import { WantedItemStatus } from './ListingWantedItems/ListingWantedItems';
import { WantedBulkEditViewModel } from './WantedBulkEditViewModel';
import { wantedText } from './wantedText';
import './Watchlist.css';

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

/** Previews the selected rows before applying one atomic change. */
export const WantedBulkEdit = withViewModel<WantedBulkEditViewModel, WantedBulkEditProps>(WantedBulkEditViewModel, ({ viewModel, props: { workspaceId, rows, names, selection, onApplied } }) => {
    const text = useTranslation(wantedText);
    const format = useMessageFormat();
    const characters = useCharacterNames(workspaceId.toString());
    const [bulk] = ApplyWantedBulkEdit.use();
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

    const apply = () => {
        if (!action) return Promise.resolve({});
        const changing = planned.filter(entry => !entry.skip).map(entry => entry.row);
        return viewModel.apply(bulk, { workspaceId, action, moveTo: target[0], rows: changing.map(row => row.wanted) },
            text.bulk.failed, undoToast.expect);
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (!applied) return;
        selection.clear();
        onApplied();
    };

    return <>
        <BulkEditBar count={selected.length} selection={selection} shown={rows.map(row => row.id)}>
            <Button size='small' variant='outline' onClick={() => setAction('move')}>{text.bulk.move}</Button>
            <Button size='small' variant='outline' onClick={() => setAction('remove')}>{text.bulk.remove}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={action === 'move' ? text.bulk.moveTitle : text.bulk.removeTitle} rows={planned} undoable
                maxRows={action === 'move' ? Math.floor(maxBulkChanges / 2) : maxBulkChanges}
                ready={action === 'remove' || target.length > 0} onApply={apply} onClose={close}>
                {action === 'move' && <>
                    <p className='watchlist-hint'>{text.bulk.moveHelp}</p>
                    <BulkCharacterSelect characters={characters} value={target} onChange={setTarget} />
                </>}
            </BulkEditDialog>
        )}
        {undoToast.element}
    </>;
});
